"""ImmortalClerk generation server.

Runs on the machine with the GPU, next to Forge (images) and Ollama (stories). It starts them, keeps them
reachable only from this machine, and offers game instances a small API over the network:

    GET  /v1/health  -> {"ok", "images", "stories", "queue": {"images", "stories"}, "clients"}
    POST /v1/image   {"label", "prompt", "init_image"?, "denoising_strength"?, "width"?, "height"?}
                     -> {"image": base64 PNG, "seconds", "waited"}
    POST /v1/chat    {"what"?, "system", "user", "format"?, "temperature"?}
                     -> {"content": the model's answer}

Each game instance sends an X-Client-Id header. Requests are queued per client and served in turns, so a game
generating its start images doesn't hold the others back. If config "key" is set, every request must carry it
in an X-ImmortalClerk-Key header.

Only the Python standard library is used: Forge's bundled Python runs it (see start_server.bat).
"""

import base64
import binascii
import collections
import hmac
import json
import os
import socket
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

HERE = os.path.dirname(os.path.abspath(__file__))
MAX_BODY = 16 * 1024 * 1024
MAX_TEXT = 8000

DEFAULT_CONFIG = {
    "host": "0.0.0.0",
    "port": 8790,
    "key": "",
    "start_backends": True,
    "backend_startup_seconds": 600,
    "request_timeout_seconds": 1800,
    "forge": {
        "folder": "../forge",
        "url": "http://127.0.0.1:7860",
        "checkpoint": "sd_turbo.safetensors",
        "modules": [],
        "steps": 4,
        "sampler": "Euler a",
        "scheduler": "SGM Uniform",
        "cfg_scale": 1.0,
        "gpu_reserve_mb": 1024,
        "max_size": 1024,
    },
    "ollama": {
        "folder": "../ollama",
        "port": 11435,
        "model": "llama3.2:3b",
        "run_on_cpu": False,
        "keep_alive": "30m",
    },
}


def log(message):
    print(time.strftime("%H:%M:%S ") + message, flush=True)


def merge(base, override):
    result = dict(base)
    for key, value in override.items():
        if isinstance(value, dict) and isinstance(result.get(key), dict):
            result[key] = merge(result[key], value)
        else:
            result[key] = value
    return result


def load_config():
    path = os.path.join(HERE, "server_config.json")
    if len(sys.argv) > 1:
        path = os.path.abspath(sys.argv[1])
    config = DEFAULT_CONFIG
    if os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            config = merge(DEFAULT_CONFIG, json.load(f))
        log("Settings from " + path)
    for section in ("forge", "ollama"):
        config[section]["folder"] = os.path.abspath(os.path.join(HERE, config[section]["folder"]))
    return config


# ------------------------------------------------------------------ HTTP to the backends

def http_json(url, body=None, timeout=60):
    data = None if body is None else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(url, data=data, method="GET" if body is None else "POST")
    if data is not None:
        request.add_header("Content-Type", "application/json")
    with urllib.request.urlopen(request, timeout=timeout) as response:
        return json.loads(response.read().decode("utf-8"))


def port_open(port):
    try:
        with socket.create_connection(("127.0.0.1", port), timeout=0.5):
            return True
    except OSError:
        return False


class BackendError(Exception):
    def __init__(self, status, message):
        super().__init__(message)
        self.status = status


# ------------------------------------------------------------------ Fair queue

class Job:
    def __init__(self, client, payload):
        self.client = client
        self.payload = payload
        self.queued = time.time()
        self.done = threading.Event()
        self.result = None
        self.error = None
        self.cancelled = False


class FairQueue:
    """One queue per client, served in turns: each client gets one job before any client gets a second."""

    def __init__(self):
        self._queues = collections.OrderedDict()
        self._lock = threading.Condition()

    def put(self, job):
        with self._lock:
            self._queues.setdefault(job.client, collections.deque()).append(job)
            self._lock.notify()

    def get(self):
        with self._lock:
            while True:
                for client in list(self._queues):
                    queue = self._queues[client]
                    # This client goes to the back of the line.
                    self._queues.move_to_end(client)
                    while queue:
                        job = queue.popleft()
                        if not job.cancelled:
                            if not queue:
                                del self._queues[client]
                            return job
                    del self._queues[client]
                self._lock.wait()

    def size(self):
        with self._lock:
            return sum(len(q) for q in self._queues.values())


class Worker:
    """Runs one backend's jobs one at a time (the GPU does one thing at a time anyway)."""

    def __init__(self, name, backend):
        self.name = name
        self.backend = backend
        self.queue = FairQueue()
        threading.Thread(target=self._run, name=name, daemon=True).start()

    def submit(self, client, payload, timeout):
        job = Job(client, payload)
        self.queue.put(job)
        if not job.done.wait(timeout):
            job.cancelled = True
            raise BackendError(504, "Waited more than %d s for the %s." % (timeout, self.name))
        if job.error is not None:
            raise job.error
        return job.result

    def _run(self):
        while True:
            job = self.queue.get()
            try:
                job.result = self.backend.run(job)
            except BackendError as e:
                job.error = e
            except Exception as e:  # A backend bug must not stop the worker.
                job.error = BackendError(500, "%s failed: %s" % (self.name, e))
            job.done.set()


# ------------------------------------------------------------------ Forge (images)

class Forge:
    def __init__(self, config):
        self.config = config["forge"]
        self.startup_seconds = config["backend_startup_seconds"]
        self.url = self.config["url"].rstrip("/")
        self.port = int(self.url.rsplit(":", 1)[1].split("/")[0])
        self.model_selected = False
        self.process = None

    def start(self):
        if port_open(self.port):
            log("Forge is already running at " + self.url)
            return
        run_bat = os.path.join(self.config["folder"], "run.bat")
        if not os.path.exists(run_bat):
            log("No run.bat in " + self.config["folder"] + ": images are unavailable.")
            return
        env = dict(os.environ)
        # Forge's scripts call each other by bare name, which fails when this variable is set.
        env.pop("NoDefaultCurrentDirectoryInExePath", None)
        # Forge listens on 127.0.0.1 only (no --listen): the game reaches it through this server.
        self.process = subprocess.Popen(["cmd.exe", "/c", "run.bat"], cwd=self.config["folder"], env=env,
                                        creationflags=subprocess.CREATE_NEW_CONSOLE)
        log("Starting Forge from " + self.config["folder"] + " (the first start takes a few minutes).")

    def up(self):
        try:
            http_json(self.url + "/sdapi/v1/options", timeout=5)
            return True
        except Exception:
            return False

    def wait_until_up(self):
        give_up = time.time() + self.startup_seconds
        while not self.up():
            if time.time() > give_up:
                raise BackendError(503, "Forge isn't answering at " + self.url + ".")
            time.sleep(3)

    def select_model(self):
        """Points Forge at the checkpoint and its extra modules; Forge wants the modules' full paths."""
        paths = []
        if self.config["modules"]:
            modules = http_json(self.url + "/sdapi/v1/sd-modules")
            for name in self.config["modules"]:
                found = [m["filename"] for m in modules if os.path.basename(m["filename"]) == name]
                if not found:
                    raise BackendError(500, "Forge has no " + name + " in its VAE or text_encoder folders.")
                paths.append(found[0])
        # A checkpoint added since Forge started is only known after a refresh.
        http_json(self.url + "/sdapi/v1/refresh-checkpoints", {})
        http_json(self.url + "/sdapi/v1/options", {
            "sd_model_checkpoint": self.config["checkpoint"],
            "forge_inference_memory": self.config["gpu_reserve_mb"],
            "forge_additional_modules": paths,
        })
        self.model_selected = True
        log("Forge uses " + self.config["checkpoint"])

    def run(self, job):
        p = job.payload
        self.wait_until_up()
        if not self.model_selected:
            self.select_model()
        size_limit = int(self.config["max_size"])

        def size(value):
            return max(64, min(size_limit, int(value) // 8 * 8))

        body = {
            "prompt": p["prompt"],
            "negative_prompt": "",
            "steps": int(self.config["steps"]),
            "cfg_scale": float(self.config["cfg_scale"]),
            "sampler_name": self.config["sampler"],
            "scheduler": self.config["scheduler"],
            "width": size(p.get("width", 512)),
            "height": size(p.get("height", 512)),
            "seed": -1,
        }
        endpoint = "/sdapi/v1/txt2img"
        if p.get("init_image"):
            body["init_images"] = [p["init_image"]]
            body["denoising_strength"] = max(0.0, min(1.0, float(p.get("denoising_strength", 0.6))))
            endpoint = "/sdapi/v1/img2img"
        started = time.time()
        try:
            reply = http_json(self.url + endpoint, body, timeout=900)
        except urllib.error.HTTPError as e:
            raise BackendError(502, "Forge refused the image: %s %s" % (e.code, e.read()[:300]))
        except (urllib.error.URLError, OSError) as e:
            # Forge restarted or stopped: select the model again next time.
            self.model_selected = False
            raise BackendError(503, "Forge stopped answering: %s" % e)
        images = reply.get("images") or []
        if not images:
            raise BackendError(502, "Forge returned no image.")
        seconds = time.time() - started
        waited = started - job.queued
        log("image  %-10s %-40.40s %5.1f s (waited %.1f s)" % (job.client[:10], p.get("label", ""), seconds, waited))
        return {"image": images[0], "seconds": round(seconds, 2), "waited": round(waited, 2)}


# ------------------------------------------------------------------ Ollama (stories)

class Ollama:
    def __init__(self, config):
        self.config = config["ollama"]
        self.startup_seconds = config["backend_startup_seconds"]
        self.port = int(self.config["port"])
        self.url = "http://127.0.0.1:%d" % self.port
        self.process = None

    def start(self):
        if port_open(self.port):
            log("Ollama is already running at " + self.url)
            return
        exe = os.path.join(self.config["folder"], "ollama.exe")
        if not os.path.exists(exe):
            log("No ollama.exe in " + self.config["folder"] + ": stories are unavailable.")
            return
        env = dict(os.environ)
        env["OLLAMA_MODELS"] = os.path.join(self.config["folder"], "models")
        env["OLLAMA_HOST"] = "127.0.0.1:%d" % self.port
        self.process = subprocess.Popen([exe, "serve"], cwd=self.config["folder"], env=env,
                                        creationflags=subprocess.CREATE_NEW_CONSOLE)
        log("Starting Ollama from " + self.config["folder"])

    def up(self):
        try:
            http_json(self.url + "/api/version", timeout=5)
            return True
        except Exception:
            return False

    def run(self, job):
        p = job.payload
        give_up = time.time() + self.startup_seconds
        while not self.up():
            if time.time() > give_up:
                raise BackendError(503, "Ollama isn't answering at " + self.url + ".")
            time.sleep(2)
        options = {"temperature": max(0.0, min(2.0, float(p.get("temperature", 0.9))))}
        if self.config["run_on_cpu"]:
            options["num_gpu"] = 0
        body = {
            "model": self.config["model"],
            "stream": False,
            "keep_alive": self.config["keep_alive"],
            "options": options,
            "messages": [{"role": "system", "content": p["system"]}, {"role": "user", "content": p["user"]}],
        }
        if p.get("format") is not None:
            body["format"] = p["format"]
        started = time.time()
        try:
            reply = http_json(self.url + "/api/chat", body, timeout=600)
        except urllib.error.HTTPError as e:
            raise BackendError(502, "Ollama refused the chat: %s %s" % (e.code, e.read()[:300]))
        except (urllib.error.URLError, OSError) as e:
            raise BackendError(503, "Ollama stopped answering: %s" % e)
        content = (reply.get("message") or {}).get("content")
        if content is None:
            raise BackendError(502, "Ollama returned no answer.")
        log("story  %-10s %-40.40s %5.1f s" % (job.client[:10], p.get("what", ""), time.time() - started))
        return {"content": content}


# ------------------------------------------------------------------ Game API

class Handler(BaseHTTPRequestHandler):
    server_version = "ImmortalClerkGeneration/1"
    protocol_version = "HTTP/1.1"

    def log_message(self, format, *args):
        pass  # Jobs are logged by the backends.

    def reply(self, status, payload):
        data = json.dumps(payload).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def authorised(self):
        key = self.server.config["key"]
        if key and not hmac.compare_digest(self.headers.get("X-ImmortalClerk-Key", ""), key):
            self.reply(401, {"error": "Wrong or missing X-ImmortalClerk-Key."})
            return False
        return True

    def client(self):
        client = (self.headers.get("X-Client-Id") or self.client_address[0])[:64]
        with self.server.clients_lock:
            self.server.clients[client] = time.time()
        return client

    def do_GET(self):
        if not self.authorised():
            return
        if self.path.split("?")[0] != "/v1/health":
            self.reply(404, {"error": "Unknown path."})
            return
        server = self.server
        with server.clients_lock:
            recent = sum(1 for t in server.clients.values() if time.time() - t < 600)
        self.reply(200, {
            "ok": True,
            "images": server.forge.up(),
            "stories": server.ollama.up(),
            "queue": {"images": server.images.queue.size(), "stories": server.stories.queue.size()},
            "clients": recent,
        })

    def do_POST(self):
        if not self.authorised():
            return
        path = self.path.split("?")[0]
        length = int(self.headers.get("Content-Length") or 0)
        if length <= 0 or length > MAX_BODY:
            self.reply(413, {"error": "The body must be between 1 byte and %d MB." % (MAX_BODY // 1048576)})
            return
        try:
            payload = json.loads(self.rfile.read(length).decode("utf-8"))
            if not isinstance(payload, dict):
                raise ValueError("not an object")
        except (ValueError, UnicodeDecodeError) as e:
            self.reply(400, {"error": "The body isn't JSON: %s" % e})
            return

        try:
            if path == "/v1/image":
                worker, payload = self.server.images, self.check_image(payload)
            elif path == "/v1/chat":
                worker, payload = self.server.stories, self.check_chat(payload)
            else:
                self.reply(404, {"error": "Unknown path."})
                return
            result = worker.submit(self.client(), payload, self.server.config["request_timeout_seconds"])
            self.reply(200, result)
        except BackendError as e:
            self.reply(e.status, {"error": str(e)})
        except (BrokenPipeError, ConnectionResetError):
            pass  # The game gave up waiting.

    @staticmethod
    def text(payload, name, required=True):
        value = payload.get(name)
        if value is None and not required:
            return None
        if not isinstance(value, str) or not value.strip():
            raise BackendError(400, '"%s" must be a non-empty string.' % name)
        return value[:MAX_TEXT]

    def check_image(self, payload):
        checked = {
            "label": str(payload.get("label", ""))[:200],
            "prompt": self.text(payload, "prompt"),
            "width": payload.get("width", 512),
            "height": payload.get("height", 512),
            "denoising_strength": payload.get("denoising_strength", 0.6),
        }
        try:
            float(checked["denoising_strength"]), int(checked["width"]), int(checked["height"])
        except (TypeError, ValueError):
            raise BackendError(400, "width, height and denoising_strength must be numbers.")
        init = payload.get("init_image")
        if init:
            try:
                base64.b64decode(init, validate=True)
            except (binascii.Error, ValueError, TypeError):
                raise BackendError(400, '"init_image" must be a base64 PNG.')
            checked["init_image"] = init
        return checked

    def check_chat(self, payload):
        fmt = payload.get("format")
        if fmt is not None and not isinstance(fmt, (dict, str)):
            raise BackendError(400, '"format" must be a JSON schema or "json".')
        try:
            temperature = float(payload.get("temperature", 0.9))
        except (TypeError, ValueError):
            raise BackendError(400, '"temperature" must be a number.')
        return {
            "what": str(payload.get("what", ""))[:200],
            "system": self.text(payload, "system"),
            "user": self.text(payload, "user"),
            "format": fmt,
            "temperature": temperature,
        }


class GenerationServer(ThreadingHTTPServer):
    daemon_threads = True

    def __init__(self, config):
        self.config = config
        self.forge = Forge(config)
        self.ollama = Ollama(config)
        self.images = Worker("image generator", self.forge)
        self.stories = Worker("story writer", self.ollama)
        self.clients = {}
        self.clients_lock = threading.Lock()
        super().__init__((config["host"], int(config["port"])), Handler)


def addresses():
    try:
        names = {info[4][0] for info in socket.getaddrinfo(socket.gethostname(), None, socket.AF_INET)}
        return sorted(n for n in names if not n.startswith("127."))
    except OSError:
        return []


def main():
    config = load_config()
    server = GenerationServer(config)
    if config["start_backends"]:
        server.forge.start()
        server.ollama.start()
    port = config["port"]
    log("Generation server listening on %s:%d" % (config["host"], port))
    if config["host"] in ("0.0.0.0", ""):
        for address in addresses():
            log("  games on the network use  -server http://%s:%d" % (address, port))
    log("  key required: " + ("yes" if config["key"] else "no (set \"key\" in server_config.json)"))
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        log("Stopping.")


if __name__ == "__main__":
    main()
