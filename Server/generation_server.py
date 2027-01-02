"""ImmortalClerk generation server.

Runs on the machine with the GPU, next to Forge (images) and Ollama (stories). It starts them, keeps them
reachable only from this machine, and offers game instances a small API over the network:

    GET  /v1/health  -> {"ok", "images", "stories", "queue": {"images", "stories"}, "clients"}
    POST /v1/image   {"label", "prompt", "init_image"?, "denoising_strength"?, "width"?, "height"?}
                     -> {"image": base64 JPEG, "seconds", "waited"}
    POST /v1/chat    {"what"?, "system", "user", "format"?, "temperature"?}
                     -> {"content": the model's answer}

Each game instance sends an X-Client-Id header. Requests are queued per client and served in turns, so a game
generating its start images doesn't hold the others back.

Safe to put on the internet:
- every request must carry one of the configured keys in an X-ImmortalClerk-Key header (a server listening
  beyond this computer refuses to start without one); addresses that keep sending wrong keys are blocked
  (visitors through a tunnel or a proxy one by one, and never this computer's own programs);
- with "tls" set, it speaks HTTPS only (the installer makes a self-signed certificate; games pin its SHA-256);
- each key has a limit on queued jobs and on requests per minute, and the number of connections is capped;
- Forge and Ollama stay reachable only from this computer;
- web pages may only call it from this computer, or from the addresses in "web_origins" (the browser version).

Only the Python standard library is needed: Forge's bundled Python runs it (see start_server.bat). Pictures are
shrunk with Pillow, which comes with Forge; without it they are sent as painted.

Silent mode (--silent, or when run by pythonw.exe): no window at all. The server writes to logs/server.log and
starts Forge and Ollama without windows, their output in logs/forge.log and logs/ollama.log. A second copy
started while one is running exits quietly, so it can be started at every logon (Register-Autostart.ps1).
"""

import base64
import binascii
import collections
import hashlib
import hmac
import io
import json
import os
import re
import socket
import ssl
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import halve_model

HERE = os.path.dirname(os.path.abspath(__file__))
FLAGS = {a for a in sys.argv[1:] if a.startswith("--")}
ARGS = [a for a in sys.argv[1:] if not a.startswith("--")]
# pythonw.exe has no console: there is nowhere to print.
SILENT = "--silent" in FLAGS or sys.stdout is None
LOG_DIR = os.path.join(HERE, "logs")
_log_file = None
_log_lock = threading.Lock()
MAX_BODY = 16 * 1024 * 1024
# How much of a refused request is read to keep its connection usable.
MAX_REFUSED_BODY = 1024 * 1024
MAX_TEXT = 8000

DEFAULT_CONFIG = {
    "host": "127.0.0.1",
    "port": 8790,
    # One key per player or group: any of them is accepted.
    "keys": [],
    "key": "",
    # {"cert": "cert.pem", "key": "key.pem"}, paths relative to this file: HTTPS only.
    "tls": None,
    # Where the browser (WebGL) version is served from, like "https://clerk.example.org". Pages served by the
    # player's own computer (localhost) are always accepted.
    "web_origins": [],
    "limits": {
        "max_connections": 64,
        "queued_images_per_key": 96,
        "queued_stories_per_key": 24,
        "requests_per_minute_per_key": 240,
        "failed_keys_before_block": 10,
        "block_minutes": 15,
    },
    "start_backends": True,
    "backend_startup_seconds": 600,
    "request_timeout_seconds": 1800,
    "forge": {
        "folder": "../forge",
        "url": "http://127.0.0.1:7860",
        # The half-size copy of sd_turbo.safetensors, made from it the first time (halve_model.py).
        "checkpoint": "sd_turbo_fp16.safetensors",
        "modules": [],
        "steps": 4,
        "sampler": "Euler a",
        "scheduler": "SGM Uniform",
        "cfg_scale": 1.0,
        "gpu_reserve_mb": 1024,
        # Keeps the painter in 8 bits instead of 16: about 850 MB less video memory for practically the same pictures.
        "eight_bits": True,
        "max_size": 1024,
        # Pictures are painted at the size the game asks for (SD-Turbo needs 512 to paint well), then shrunk to this
        # before they are sent: lighter on the network and in the game's memory. 0: sent as painted.
        "send_size": 256,
        "jpeg_quality": 85,
    },
    "ollama": {
        "folder": "../ollama",
        "port": 11435,
        # False: use the Ollama already running on that port (a system-wide one, on 11434) and never start one there.
        "start": True,
        # With "start" false: the Ollama app to open when nothing answers on that port and a story is asked for. It is the
        # same shared Ollama, as if opened from the Start menu. "": never open it.
        "app": "%LOCALAPPDATA%/Programs/Ollama/ollama app.exe",
        "model": "gemma3:4b",
        "run_on_cpu": False,
        "keep_alive": "30m",
        # The most text the model can hold, question and answer, in tokens. The game's need under 1000; each 1000 more
        # takes about 300 MB. 0: Ollama's own choice.
        "context_tokens": 2048,
        # The longest answer, in tokens (about 3/4 of a word each). The game's need about 150; the model
        # sometimes never stops by itself, which would hold up the queue. 0: no limit.
        "max_tokens": 400,
        # Whether Ollama forces the answer's JSON letter by letter. Gemma ends its texts with a curly quote, which that
        # refuses, and then never stops: it is asked in words instead, and its answer checked here. None: by the model.
        "strict_json": None,
    },
}


def log(message):
    line = time.strftime("%H:%M:%S ") + message
    if not SILENT:
        print(line, flush=True)
        return
    global _log_file
    with _log_lock:
        if _log_file is None:
            os.makedirs(LOG_DIR, exist_ok=True)
            path = os.path.join(LOG_DIR, "server.log")
            # Keeps one older log; a new one starts past 5 MB.
            if os.path.exists(path) and os.path.getsize(path) > 5 * 1024 * 1024:
                os.replace(path, path + ".old")
            _log_file = open(path, "a", encoding="utf-8")
            _log_file.write("\n" + time.strftime("%Y-%m-%d") + "\n")
        _log_file.write(line + "\n")
        _log_file.flush()


def backend_window():
    """How Forge and Ollama are started: in their own windows, or hidden with their output in a log file."""
    if not SILENT:
        return {"creationflags": subprocess.CREATE_NEW_CONSOLE}


def backend_output(name):
    os.makedirs(LOG_DIR, exist_ok=True)
    out = open(os.path.join(LOG_DIR, name + ".log"), "a", encoding="utf-8", errors="replace")
    return {"creationflags": subprocess.CREATE_NO_WINDOW, "stdout": out, "stderr": subprocess.STDOUT,
            "stdin": subprocess.DEVNULL}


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
    if ARGS:
        path = os.path.abspath(ARGS[0])
    config = DEFAULT_CONFIG
    if os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            config = merge(DEFAULT_CONFIG, json.load(f))
        log("Settings from " + path)
    for section in ("forge", "ollama"):
        config[section]["folder"] = os.path.abspath(os.path.join(HERE, config[section]["folder"]))
    config["all_keys"] = [k for k in list(config.get("keys") or []) + [config.get("key") or ""] if k]
    if config.get("tls"):
        for name in ("cert", "key"):
            config["tls"][name] = os.path.abspath(os.path.join(HERE, config["tls"][name]))
    return config


def is_loopback(host):
    return host in ("127.0.0.1", "localhost", "::1")


def key_from_header(sent):
    """The key as written in the settings: the game sends unusual characters as "utf8-hex-" and hexadecimal."""
    if sent.startswith("utf8-hex-"):
        try:
            return bytes.fromhex(sent[len("utf8-hex-"):]).decode("utf-8")
        except ValueError:
            pass  # A key that only looks like it.
    return sent


def origin_allowed(origin, allowed):
    """Whether a web page served from this origin (scheme://host:port) may call the server."""
    origin = origin.strip().rstrip("/").lower()
    try:
        parts = urllib.parse.urlsplit(origin)
        host = parts.hostname
    except ValueError:
        return False
    if parts.scheme in ("http", "https") and host and is_loopback(host):
        return True
    return origin in {str(o).strip().rstrip("/").lower() for o in allowed or []}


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
    def __init__(self, client, payload, owner=None):
        self.client = client
        self.owner = owner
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

    def queued_for(self, owner):
        """Jobs waiting that were sent with this key (any game instance)."""
        with self._lock:
            return sum(1 for q in self._queues.values() for job in q if job.owner == owner and not job.cancelled)


class Worker:
    """Runs one backend's jobs one at a time (the GPU does one thing at a time anyway)."""

    def __init__(self, name, backend):
        self.name = name
        self.backend = backend
        self.queue = FairQueue()
        threading.Thread(target=self._run, name=name, daemon=True).start()

    def submit(self, client, payload, timeout, owner=None, max_queued=None):
        if max_queued is not None and self.queue.queued_for(owner) >= max_queued:
            raise BackendError(429, "Too many %s requests waiting for this key; try again later." % self.name)
        job = Job(client, payload, owner)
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

class Backend:
    """What Forge and Ollama share: if one stops (its window was closed, say), the next request starts it again."""

    def revive(self):
        if not self.may_start or port_open(self.port):
            return
        if self.process is not None and self.process.poll() is None:
            return  # Still starting.
        if time.time() - self.revived < 60:
            return
        self.revived = time.time()
        log(type(self).__name__ + " has stopped: starting it again.")
        self.start()


class Forge(Backend):
    def __init__(self, config):
        self.may_start = config["start_backends"]
        self.revived = 0
        self.config = config["forge"]
        self.startup_seconds = config["backend_startup_seconds"]
        self.url = self.config["url"].rstrip("/")
        self.port = int(self.url.rsplit(":", 1)[1].split("/")[0])
        self.model_selected = False
        self.warned = False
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
        # Forge opens its web page in the browser at each start unless it thinks it is restarting:
        # the game only uses its API, so the page is never wanted.
        env["SD_WEBUI_RESTARTING"] = "1"
        # Forge listens on 127.0.0.1 only (no --listen): the game reaches it through this server.
        self.process = subprocess.Popen(["cmd.exe", "/c", "run.bat"], cwd=self.config["folder"], env=env,
                                        **(backend_window() or backend_output("forge")))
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
            # A Forge that starts again has forgotten the model.
            self.model_selected = False
            self.revive()
            time.sleep(3)

    def make_half_model(self):
        """Makes the half-size checkpoint from the full one next to it, if only that one is there."""
        folder = os.path.join(self.config["folder"], "webui", "models", "Stable-diffusion")
        wanted = os.path.join(folder, self.config["checkpoint"])
        full = wanted.replace("_fp16.safetensors", ".safetensors")
        if full == wanted or os.path.exists(wanted) or not os.path.exists(full):
            return
        log("Making the half-size model " + self.config["checkpoint"] + " (once, up to a few minutes).")
        try:
            halve_model.halve(full, wanted)
        except (OSError, ValueError) as e:
            raise BackendError(500, "Couldn't make %s: %s" % (self.config["checkpoint"], e))

    def shrink(self, image):
        """The picture (base64), no larger than send_size."""
        limit = int(self.config["send_size"])
        if limit <= 0:
            return image
        try:
            # Imported here: Forge installs it during its first start, after this server's.
            from PIL import Image
        except ImportError:
            if not self.warned:
                self.warned = True
                log("No Pillow in this Python: pictures are sent as painted, not shrunk.")
            return image
        with Image.open(io.BytesIO(base64.b64decode(image))) as picture:
            if max(picture.size) <= limit:
                return image
            small = picture.convert("RGB")
            small.thumbnail((limit, limit), Image.LANCZOS)
        out = io.BytesIO()
        small.save(out, "JPEG", quality=int(self.config["jpeg_quality"]))
        return base64.b64encode(out.getvalue()).decode("ascii")

    def set_options(self, options):
        """Changes Forge's settings, leaving out the ones an older Forge doesn't have (it answers error 500 to them)."""
        known = http_json(self.url + "/sdapi/v1/options")
        http_json(self.url + "/sdapi/v1/options", {k: v for k, v in options.items() if k in known})

    def select_model(self):
        """Points Forge at the checkpoint and its extra modules; Forge wants the modules' full paths."""
        self.make_half_model()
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
        # Forge only reads the 8-bit setting when it loads the model, which a change of its reserve makes it do.
        # A .gguf model is already compressed.
        eight_bits = bool(self.config["eight_bits"]) and not self.config["checkpoint"].lower().endswith(".gguf")
        self.set_options({
            "forge_unet_storage_dtype": "float8-e4m3fn" if eight_bits else "Automatic",
            "forge_inference_memory": int(self.config["gpu_reserve_mb"]) + 1,
        })
        self.set_options({
            "sd_model_checkpoint": self.config["checkpoint"],
            "forge_inference_memory": self.config["gpu_reserve_mb"],
            "forge_additional_modules": paths,
            # Several times lighter than PNG for the same picture: over the internet, sending it takes far
            # longer than making it.
            "samples_format": "jpg",
            # Compressed again after shrinking: a finer one here.
            "jpeg_quality": 95 if int(self.config["send_size"]) > 0 else int(self.config["jpeg_quality"]),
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
        return {"image": self.shrink(images[0]), "seconds": round(seconds, 2), "waited": round(waited, 2)}


# ------------------------------------------------------------------ Ollama (stories)

class Ollama(Backend):
    def __init__(self, config):
        self.config = config["ollama"]
        self.app = "" if self.config["start"] else os.path.normpath(os.path.expandvars(self.config["app"] or ""))
        if not os.path.isfile(self.app):
            self.app = ""
        self.may_start = config["start_backends"] and bool(self.config["start"] or self.app)
        self.revived = 0
        # A shared Ollama opens within seconds, or isn't about to start: don't hold the queue for it.
        self.startup_seconds = (config["backend_startup_seconds"] if self.config["start"]
                                else 60 if self.may_start else 20)
        self.port = int(self.config["port"])
        self.url = "http://127.0.0.1:%d" % self.port
        self.process = None

    def start(self):
        if port_open(self.port):
            log("Ollama is already running at " + self.url)
            return
        if not self.config["start"]:
            # Not at once: at logon, it may be about to open by itself.
            log("Ollama isn't running at " + self.url + ": " + ("it will be opened for the first story."
                if self.may_start else "no stories until it is started."))
            return
        exe = os.path.join(self.config["folder"], "ollama.exe")
        if not os.path.exists(exe):
            log("No ollama.exe in " + self.config["folder"] + ": stories are unavailable.")
            return
        env = dict(os.environ)
        env["OLLAMA_MODELS"] = os.path.join(self.config["folder"], "models")
        env["OLLAMA_HOST"] = "127.0.0.1:%d" % self.port
        self.process = subprocess.Popen([exe, "serve"], cwd=self.config["folder"], env=env,
                                        **(backend_window() or backend_output("ollama")))
        log("Starting Ollama from " + self.config["folder"])

    def revive(self):
        if self.config["start"]:
            super().revive()
            return
        if not self.may_start or port_open(self.port) or time.time() - self.revived < 60:
            return
        self.revived = time.time()
        log("Ollama is closed: opening " + self.app)
        # On its own, so that it stays open when this server stops, and without taking the game's focus if it can.
        look = subprocess.STARTUPINFO()
        look.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        look.wShowWindow = 7  # SW_SHOWMINNOACTIVE
        try:
            subprocess.Popen([self.app], cwd=os.path.dirname(self.app), startupinfo=look, close_fds=True,
                             creationflags=subprocess.DETACHED_PROCESS | subprocess.CREATE_NEW_PROCESS_GROUP,
                             stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        except OSError as e:
            log("Ollama couldn't be opened: %s" % e)

    def up(self):
        try:
            http_json(self.url + "/api/version", timeout=5)
            return True
        except Exception:
            return False

    def strict_json(self):
        chosen = self.config["strict_json"]
        return "gemma" not in self.config["model"].lower() if chosen is None else bool(chosen)

    @staticmethod
    def fields_of(schema):
        """The text fields of the JSON object the game asks for, or None if it asks for something else."""
        if not isinstance(schema, dict) or schema.get("type") != "object":
            return None
        fields = schema.get("properties")
        if not isinstance(fields, dict) or not fields:
            return None
        if any(not isinstance(v, dict) or v.get("type") != "string" for v in fields.values()):
            return None
        return list(fields)

    @staticmethod
    def read_fields(content, fields):
        """The JSON object in an answer (often between ``` lines), as clean JSON with just its fields, or None."""
        start, end = content.find("{"), content.rfind("}")
        if start < 0 or end < start:
            return None
        content = content[start:end + 1]
        try:
            found = json.loads(content, strict=False)
        except ValueError:
            # Usually a text closed by a curly quote, or quotes inside it: each field's text is what lies between its
            # name and the next one's.
            names = [re.search(r'"%s"\s*:\s*["\u201c\u201d]' % re.escape(f), content) for f in fields]
            if None in names:
                return None
            found = {}
            for field, name in zip(fields, names):
                after = [n.start() for n in names if n.start() > name.start()]
                text = content[name.end():min(after) if after else len(content) - 1].strip().rstrip(",").rstrip()
                if len(text) < 2 or text[-1] not in '"\u201c\u201d':
                    return None
                found[field] = text[:-1].replace('\\"', '"').replace("\\n", " ").replace("\n", " ")
        if any(not isinstance(found.get(f), str) or not found[f].strip() for f in fields):
            return None
        return json.dumps({f: found[f].strip() for f in fields}, ensure_ascii=False)

    def run(self, job):
        p = job.payload
        give_up = time.time() + self.startup_seconds
        while not self.up():
            if time.time() > give_up:
                raise BackendError(503, "Ollama isn't answering at " + self.url + ".")
            self.revive()
            time.sleep(2)
        options = {"temperature": max(0.0, min(2.0, float(p.get("temperature", 0.9))))}
        if self.config["run_on_cpu"]:
            options["num_gpu"] = 0
        context = int(self.config["context_tokens"])
        if context > 0:
            options["num_ctx"] = context
        limit = int(self.config["max_tokens"])
        if limit > 0:
            options["num_predict"] = limit
        body = {
            "model": self.config["model"],
            "stream": False,
            "keep_alive": self.config["keep_alive"],
            "options": options,
            "messages": [{"role": "system", "content": p["system"]}, {"role": "user", "content": p["user"]}],
        }
        fields = None if self.strict_json() else self.fields_of(p.get("format"))
        if fields:
            body["messages"][0]["content"] += (" Answer only with one JSON object with exactly these text fields: " +
                                               ", ".join(json.dumps(f, ensure_ascii=False) for f in fields) + ".")
        elif p.get("format") is not None:
            body["format"] = p["format"]
        started = time.time()
        try:
            if fields:
                for attempt in range(3):
                    reply = http_json(self.url + "/api/chat", body, timeout=600)
                    content = self.read_fields((reply.get("message") or {}).get("content") or "", fields)
                    if content is not None:
                        log("story  %-10s %-40.40s %5.1f s" % (job.client[:10], p.get("what", ""), time.time() - started))
                        return {"content": content}
                    log("story  %-10s %-40.40s unreadable, trying again" % (job.client[:10], p.get("what", "")))
                raise BackendError(502, "The answer couldn't be read three times.")
            reply = http_json(self.url + "/api/chat", body, timeout=600)
            if reply.get("done_reason") == "length":
                # Cut in the middle, so its JSON can't be read: another try usually ends well.
                log("story  %-10s %-40.40s too long, trying again" % (job.client[:10], p.get("what", "")))
                reply = http_json(self.url + "/api/chat", body, timeout=600)
        except urllib.error.HTTPError as e:
            raise BackendError(502, "Ollama refused the chat: %s %s" % (e.code, e.read()[:300]))
        except (urllib.error.URLError, OSError) as e:
            raise BackendError(503, "Ollama stopped answering: %s" % e)
        content = (reply.get("message") or {}).get("content")
        if content is None:
            raise BackendError(502, "Ollama returned no answer.")
        if reply.get("done_reason") == "length":
            raise BackendError(502, "The answer was too long twice (ollama.max_tokens is %d)." % limit)
        log("story  %-10s %-40.40s %5.1f s" % (job.client[:10], p.get("what", ""), time.time() - started))
        return {"content": content}


# ------------------------------------------------------------------ Game API

class Guard:
    """Blocks addresses that keep sending wrong keys, and limits each key's requests per minute."""

    def __init__(self, limits):
        self.limits = limits
        self.lock = threading.Lock()
        self.failures = {}    # address -> [times]
        self.blocked = {}     # address -> until
        self.requests = {}    # key -> [times]

    def is_blocked(self, address):
        with self.lock:
            until = self.blocked.get(address)
            if until and until > time.time():
                return True
            self.blocked.pop(address, None)
            return False

    def failed(self, address):
        now = time.time()
        with self.lock:
            if len(self.failures) > 10000:
                # Many addresses probing: forget the ones that stopped.
                self.failures = {a: ts for a, ts in self.failures.items() if now - ts[-1] < 600}
            times = [t for t in self.failures.get(address, []) if now - t < 600] + [now]
            self.failures[address] = times
            if len(times) >= self.limits["failed_keys_before_block"]:
                self.blocked[address] = now + 60 * self.limits["block_minutes"]
                self.failures.pop(address, None)
                log("Blocked %s for %d min after %d wrong keys." % (address, self.limits["block_minutes"], len(times)))

    def allow(self, key):
        now = time.time()
        with self.lock:
            times = [t for t in self.requests.get(key, []) if now - t < 60]
            if len(times) >= self.limits["requests_per_minute_per_key"]:
                self.requests[key] = times
                return False
            times.append(now)
            self.requests[key] = times
            return True


class Handler(BaseHTTPRequestHandler):
    server_version = "ImmortalClerkGeneration/1"
    protocol_version = "HTTP/1.1"
    # Seconds a connection may take to send its request (slow clients don't hold threads forever).
    timeout = 60

    def log_message(self, format, *args):
        pass  # Jobs are logged by the backends.

    def handle(self):
        try:
            super().handle()
        except (ConnectionError, ssl.SSLError):
            pass  # The game, or the network between, dropped the connection: nobody is left to answer.

    def reply(self, status, payload):
        data = json.dumps(payload).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.allow_origin()
        self.end_headers()
        self.wfile.write(data)

    def page_allowed(self):
        """True for a game outside a browser (it sends no Origin), or a web page from an accepted address."""
        origin = self.headers.get("Origin")
        return origin is None or origin_allowed(origin, self.server.config.get("web_origins"))

    def allow_origin(self):
        """Lets the page that asked read the answer; browsers hide it otherwise."""
        origin = self.headers.get("Origin")
        if origin is not None and self.page_allowed():
            self.send_header("Access-Control-Allow-Origin", origin)
        self.send_header("Vary", "Origin")

    def do_OPTIONS(self):
        """A browser's question before a request with our headers. It carries no key: the request itself will."""
        allowed = self.headers.get("Origin") is not None and self.page_allowed()
        self.send_response(204 if allowed else 403)
        self.allow_origin()
        if allowed:
            self.send_header("Access-Control-Allow-Methods", "GET, POST")
            self.send_header("Access-Control-Allow-Headers", "Content-Type, X-Client-Id, X-ImmortalClerk-Key")
            self.send_header("Access-Control-Max-Age", "3600")
            # A page from the internet calling a server on a private network.
            if self.headers.get("Access-Control-Request-Private-Network") == "true":
                self.send_header("Access-Control-Allow-Private-Network", "true")
        self.send_header("Content-Length", "0")
        self.end_headers()

    def address(self):
        """
        Who sent the request, for the wrong keys. A tunnel or a proxy on this computer (cloudflared, Caddy) adds the
        visitor's address last in X-Forwarded-For; without it, all its visitors would be blocked together, and the
        games played here with them. "" for a program on this computer, which is never blocked.
        """
        peer = self.client_address[0]
        if not is_loopback(peer):
            return peer
        forwarded = ",".join(self.headers.get_all("X-Forwarded-For") or []).split(",")[-1].strip()
        if forwarded:
            return forwarded[:60]
        try:
            called = urllib.parse.urlsplit("//" + self.headers.get("Host", "")).hostname
        except ValueError:
            called = None
        # Called by another name: it came through something that doesn't tell who asks.
        return "" if called and is_loopback(called) else "a tunnel"

    def refuse(self, status, message):
        """
        Answers without serving. What was sent is read first: left there, it would be taken for the next request of
        this connection. Too much of it, and the connection is closed instead.
        """
        try:
            length = int(self.headers.get("Content-Length") or 0)
        except ValueError:
            length = -1
        if 0 <= length <= MAX_REFUSED_BODY:
            self.rfile.read(length)
        else:
            self.close_connection = True
        self.reply(status, {"error": message})

    def authorised(self):
        """Checks the page's address and the key; returns False after answering if either is refused."""
        if not self.page_allowed():
            self.close_connection = True
            self.refuse(403, "This web page's address isn't in \"web_origins\".")
            return False
        address = self.address()
        guard = self.server.guard
        if address and guard.is_blocked(address):
            self.refuse(403, "Too many wrong keys from this address; try again later.")
            return False
        keys = self.server.config["all_keys"]
        sent = key_from_header(self.headers.get("X-ImmortalClerk-Key", ""))
        self.key_used = ""
        if keys:
            match = [k for k in keys if hmac.compare_digest(sent.encode("utf-8"), k.encode("utf-8"))]
            if not match:
                if address:
                    guard.failed(address)
                else:
                    log("A program on this computer sent a wrong key, or none (%s)." % self.path.split("?")[0][:60])
                self.refuse(401, "Wrong or missing X-ImmortalClerk-Key.")
                return False
            self.key_used = match[0]
        if not guard.allow(self.key_used or address):
            self.refuse(429, "Too many requests for this key; slow down.")
            return False
        return True

    def owner(self):
        """Who limits apply to: the key (shared by a player's game instances), else the address."""
        return hashlib.sha256(self.key_used.encode("utf-8")).hexdigest()[:12] if self.key_used else self.client_address[0]

    def client(self):
        # Turns are taken per game instance, within its key.
        client = (self.owner() + "/" + (self.headers.get("X-Client-Id") or self.client_address[0]))[:80]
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
            self.refuse(413, "The body must be between 1 byte and %d MB." % (MAX_BODY // 1048576))
            return
        body = self.rfile.read(length)
        if len(body) < length:
            # Cut off while it was being sent: there is no request to serve, and no one to tell.
            self.close_connection = True
            log("A request from %s was cut off (%d of %d bytes)." % (self.client_address[0], len(body), length))
            return
        try:
            payload = json.loads(body.decode("utf-8"))
            if not isinstance(payload, dict):
                raise ValueError("not an object")
        except (ValueError, UnicodeDecodeError) as e:
            self.reply(400, {"error": "The body isn't JSON: %s" % e})
            return

        try:
            limits = self.server.config["limits"]
            if path == "/v1/image":
                worker, payload = self.server.images, self.check_image(payload)
                max_queued = limits["queued_images_per_key"]
            elif path == "/v1/chat":
                worker, payload = self.server.stories, self.check_chat(payload)
                max_queued = limits["queued_stories_per_key"]
            else:
                self.reply(404, {"error": "Unknown path."})
                return
            result = worker.submit(self.client(), payload, self.server.config["request_timeout_seconds"],
                                   self.owner(), max_queued)
            self.reply(200, result)
        except BackendError as e:
            self.reply(e.status, {"error": str(e)})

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
                raise BackendError(400, '"init_image" must be a base64 JPEG or PNG.')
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
    request_queue_size = 64
    # On Windows, address reuse lets a second copy bind the same port unnoticed: the port must be ours alone.
    allow_reuse_address = False

    def server_bind(self):
        if hasattr(socket, "SO_EXCLUSIVEADDRUSE"):
            self.socket.setsockopt(socket.SOL_SOCKET, socket.SO_EXCLUSIVEADDRUSE, 1)
        super().server_bind()

    def __init__(self, config):
        self.config = config
        self.forge = Forge(config)
        self.ollama = Ollama(config)
        self.images = Worker("image generator", self.forge)
        self.stories = Worker("story writer", self.ollama)
        self.clients = {}
        self.clients_lock = threading.Lock()
        self.guard = Guard(config["limits"])
        self.connections = threading.BoundedSemaphore(int(config["limits"]["max_connections"]))
        self.tls = None
        if config.get("tls"):
            self.tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
            self.tls.minimum_version = ssl.TLSVersion.TLSv1_2
            self.tls.load_cert_chain(config["tls"]["cert"], config["tls"]["key"])
        super().__init__((config["host"], int(config["port"])), Handler)

    def process_request(self, request, client_address):
        # Past the connection cap, new connections are dropped instead of starting threads.
        if not self.connections.acquire(blocking=False):
            self.shutdown_request(request)
            return
        super().process_request(request, client_address)

    def process_request_thread(self, request, client_address):
        try:
            if self.tls is not None:
                request.settimeout(Handler.timeout)
                try:
                    request = self.tls.wrap_socket(request, server_side=True)
                except (ssl.SSLError, OSError):
                    # Not TLS, or a scanner: drop it.
                    self.shutdown_request(request)
                    return
            super().process_request_thread(request, client_address)
        finally:
            self.connections.release()


def addresses():
    try:
        names = {info[4][0] for info in socket.getaddrinfo(socket.gethostname(), None, socket.AF_INET)}
        return sorted(n for n in names if not n.startswith("127."))
    except OSError:
        return []


def fingerprint(cert_path):
    with open(cert_path, encoding="ascii") as f:
        der = ssl.PEM_cert_to_DER_cert(f.read())
    return hashlib.sha256(der).hexdigest().upper()


def main():
    config = load_config()
    if not is_loopback(config["host"]) and not config["all_keys"]:
        log("Refusing to listen on %s without a key: set \"keys\" in server_config.json "
            "(or listen on 127.0.0.1 only)." % config["host"])
        sys.exit(1)
    try:
        server = GenerationServer(config)
    except OSError as e:
        # Started at logon while a copy is already running: that copy serves.
        log("Port %s is taken (%s): is the server already running? Exiting." % (config["port"], e))
        sys.exit(0 if SILENT else 1)
    if config["start_backends"]:
        server.forge.start()
        server.ollama.start()
    port = config["port"]
    scheme = "https" if server.tls else "http"
    log("Generation server listening on %s://%s:%d" % (scheme, config["host"], port))
    if config["host"] in ("0.0.0.0", ""):
        for address in addresses():
            log("  on this network: -server %s://%s:%d" % (scheme, address, port))
        log("  from the internet: -server %s://<this network's public address>:%d (forward the port on the router)"
            % (scheme, port))
    log("  keys: %d" % len(config["all_keys"]) + ("" if config["all_keys"] else " (only this computer can connect)"))
    if server.tls:
        log("  certificate SHA-256 (games use -server-cert): " + fingerprint(config["tls"]["cert"]))
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        log("Stopping.")


if __name__ == "__main__":
    main()
