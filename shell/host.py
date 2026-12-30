"""Runs gentoolarp-shell's QML on Windows. Commands arrive on stdin from WindowsTiled.exe."""
import ctypes, json, os, sys, threading
from pathlib import Path
from urllib.parse import quote, unquote
from PySide6 import QtMultimedia  # makes PyInstaller bundle video support
from PySide6.QtCore import QMetaObject, Q_ARG, QObject, QTimer, QUrl, QFileInfo, QSize, Signal, Slot, Property
from PySide6.QtGui import QFontDatabase
from PySide6.QtQml import QQmlApplicationEngine
from PySide6.QtQuick import QQuickImageProvider
from PySide6.QtWidgets import QApplication, QFileIconProvider

BASE = Path(getattr(sys, "_MEIPASS", Path(__file__).parent))
QML = BASE / "qml"
EXE = Path(sys.executable).parent if getattr(sys, "frozen", False) else BASE
DATA = Path(os.environ.get("APPDATA", Path.home())) / "WindowsTiled"

def local(path):
    return QUrl(path).toLocalFile() if path.startswith("file:") else path

def apps():
    found = {}
    for root in (os.environ.get("APPDATA"), os.environ.get("PROGRAMDATA")):
        if root:
            for link in Path(root, "Microsoft/Windows/Start Menu").rglob("*.lnk"):
                p = str(link)
                found.setdefault(link.stem, dict(id=link.stem, name=link.stem, icon=p, execString=p, genericName="", comment="", keywords=[], categories=[],
                                                 command=[p], noDisplay=False, runInTerminal=False, workingDirectory=""))
    return list(found.values())

def themes():
    settings = {}
    try:
        for line in (DATA / "settings.ini").read_text("utf-8-sig").splitlines():
            key, _, value = line.partition("=")
            settings[key] = value
    except OSError:
        pass
    base = json.loads((QML / "colors.json").read_text("utf-8"))
    out = []
    for d in sorted((EXE / "themes").glob("*")):
        video = next(d.glob("*.mp4"), None)
        if video:
            colors = json.loads((d / "colors.json").read_text("utf-8"))
            out.append((d.name, colors, d / "preview.jpg", video, video))
    folder = Path(settings.get("folder") or Path.home() / "Pictures")
    for f in sorted(folder.rglob("*"))[:200]:
        kind = f.suffix.lower()
        if kind in (".jpg", ".jpeg", ".png", ".bmp", ".mp4"):
            colors = dict(base)
            tint = settings.get("color:" + str(f))
            if tint:
                colors["barAccent"] = "#" + tint
            out.append((f.stem, colors, None if kind == ".mp4" else f, f if kind == ".mp4" else None, f))
    url = lambda p: QUrl.fromLocalFile(str(p)).toString() if p and p.exists() else ""
    return [dict(name=n, colors=c, preview=url(p), video=url(v), file=str(f)) for n, c, p, v, f in out[:60]]

class Icons(QQuickImageProvider):
    def __init__(self):
        super().__init__(QQuickImageProvider.Pixmap)
    def requestPixmap(self, name, size, wanted):
        return QFileIconProvider().icon(QFileInfo(unquote(name))).pixmap(QSize(96, 96))

class Host(QObject):
    command = Signal(str)
    themeChanged = Signal()
    listChanged = Signal()

    workspaceChanged = Signal()
    workspace = Property(int, lambda s: s._ws, notify=workspaceChanged)
    _ws, _previous, _glass = 1, 0, False

    @Slot(str, result=str)
    def path(self, name):
        return str(QML / name)

    @Slot(str)
    def send(self, line):
        print(line, flush=True)

    @Slot()
    def remember(self):
        if os.name == "nt":
            self._previous = ctypes.windll.user32.GetForegroundWindow()

    @Slot(str)
    def type(self, text):
        QApplication.clipboard().setText(text)
        if os.name != "nt":
            return
        user = ctypes.windll.user32
        user.SetForegroundWindow(self._previous)
        def paste():
            for key, up in ((0x11, 0), (0x56, 0), (0x56, 2), (0x11, 2)):
                user.keybd_event(key, 0, up, 0)
        QTimer.singleShot(80, paste)

    @Slot(QObject, float, float, float, float, float)
    def shape(self, window, x, y, w, h, r):
        """Acrylic blur, clipped to the bar's current shape so it morphs with it."""
        if os.name != "nt":
            return
        hwnd, k = int(window.winId()), window.devicePixelRatio()
        if not self._glass:
            class Accent(ctypes.Structure):
                _fields_ = [("state", ctypes.c_int), ("flags", ctypes.c_int), ("color", ctypes.c_uint), ("anim", ctypes.c_int)]
            class Data(ctypes.Structure):
                _fields_ = [("attr", ctypes.c_int), ("data", ctypes.c_void_p), ("size", ctypes.c_size_t)]
            accent = Accent(4, 2, 0x70201812, 0)  # 4 = acrylic; colour is AABBGGRR
            data = Data(19, ctypes.cast(ctypes.byref(accent), ctypes.c_void_p), ctypes.sizeof(accent))
            ctypes.windll.user32.SetWindowCompositionAttribute(ctypes.c_void_p(hwnd), ctypes.byref(data))
            self._glass = True
        region = ctypes.windll.gdi32.CreateRoundRectRgn(*(round(v * k) for v in (x, y, x + w + 1, y + h + 1, 2 * r, 2 * r)))
        ctypes.windll.user32.SetWindowRgn(ctypes.c_void_p(hwnd), ctypes.c_void_p(region), True)

    def __init__(self):
        super().__init__()
        self._apps, self._themes, self._current = apps(), themes(), ""

    apps = Property("QVariantList", lambda s: s._apps, notify=listChanged)
    themes = Property("QVariantList", lambda s: s._themes, notify=listChanged)
    current = Property(str, lambda s: s._current, notify=listChanged)

    @Slot(str, result=str)
    def env(self, name):
        return os.environ.get(name) or str(Path.home())

    @Slot(str, result=str)
    def icon(self, path):
        return "image://winicon/" + quote(path, safe="") if path.lower().endswith(".lnk") else ""

    @Slot(str, result=str)
    def read(self, path):
        try:
            return Path(local(path)).read_text("utf-8")
        except OSError:
            return ""

    @Slot(str, str)
    def write(self, path, text):
        target = Path(local(path))
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(text, "utf-8")

    @Slot(str)
    def run(self, path):
        try:
            os.startfile(path)
        except OSError as e:
            print(e, file=sys.stderr)

    @Slot(int)
    def apply(self, index):
        theme = self._themes[index]
        self._current = theme["name"]
        (QML / "colors.json").write_text(json.dumps(theme["colors"]), "utf-8")
        self.themeChanged.emit()
        self.listChanged.emit()
        print("wall " + theme["file"], flush=True)

def main():
    if sys.stdout:
        sys.stdout.reconfigure(encoding="utf-8")
    app = QApplication(sys.argv)
    app.setQuitOnLastWindowClosed(False)
    QFontDatabase.addApplicationFont(str(QML / "fonts" / "SymbolsNerdFont-Regular.ttf"))
    host = Host()
    engine = QQmlApplicationEngine()
    engine.addImageProvider("winicon", Icons())
    engine.addImportPath(str(QML))
    engine.rootContext().setContextProperty("host", host)
    engine.load(QUrl.fromLocalFile(str(QML / "Stage.qml")))
    if not engine.rootObjects():
        sys.exit(1)
    stage = engine.rootObjects()[0]

    def handle(line):
        if line == "quit":
            app.quit()
        elif line.startswith("ws "):
            host._ws = int(line[3:])
            host.workspaceChanged.emit()
        else:
            host._apps, host._themes = apps(), themes()
            host.listChanged.emit()
            QMetaObject.invokeMethod(stage, "open", Q_ARG("QVariant", line))

    def listen():
        for line in sys.stdin:
            host.command.emit(line.strip())
        host.command.emit("quit")

    host.command.connect(handle)
    threading.Thread(target=listen, daemon=True).start()
    sys.exit(app.exec())

if __name__ == "__main__":
    main()
