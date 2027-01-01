"""La fenetre de l'outil. Le travail se fait dans un autre fil ; il parle a la fenetre par une file de messages."""
import os, queue, subprocess, sys, threading, traceback
import tkinter as tk
from tkinter import filedialog, ttk
import dossiers, travail
from travail import Stop, text
BACK, INK, SOFT, ACCENT, BAD, LINE = '#ffffff', '#22302a', '#5f6f67', '#2f8f57', '#b3372f', '#dfe6e2'

HOME = os.path.join(os.path.expanduser('~'), 'EmotionsTS3')                      # sans dossier Mods connu


class Cancelled(Exception): pass


class Window:
    def __init__(self, root):
        self.root, self.news, self.stop, self.busy, self.closing = root, queue.Queue(), threading.Event(), False, False
        self.out = None
        root.title('EmotionsTS3'); root.configure(bg=BACK); root.resizable(True, False)
        icon = next((p for p in (os.path.join(getattr(sys, '_MEIPASS', ''), 'emotionsts3_1_2.png'), os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'icons', 'emotionsts3_1_2.png')) if os.path.isfile(p)), None)
        if icon: self.icon = tk.PhotoImage(file=icon); root.iconphoto(True, self.icon)
        style = ttk.Style()
        if sys.platform != 'win32': style.theme_use('clam')
        for name in ('TFrame', 'TLabel', 'TCheckbutton'): style.configure(name, background=BACK, foreground=INK)
        style.map('TCheckbutton', background=[('active', BACK)])
        style.configure('Soft.TLabel', foreground=SOFT); style.configure('Bad.TLabel', foreground=BAD); style.configure('Good.TLabel', foreground=ACCENT)
        style.configure('Title.TLabel', font=('TkDefaultFont', 14, 'bold')); style.configure('Name.TLabel', font=('TkDefaultFont', 10, 'bold'))
        if sys.platform != 'win32':                # sous Windows, les boutons gardent l'aspect du systeme
            style.configure('Go.TButton', background=ACCENT, foreground=BACK, bordercolor=ACCENT)
            style.map('Go.TButton', background=[('disabled', LINE), ('active', '#257446')], foreground=[('disabled', SOFT)])
        style.configure('Horizontal.TProgressbar', background=ACCENT, troughcolor=LINE)
        f = ttk.Frame(root, padding=22); f.pack(fill='both', expand=True); f.columnconfigure(0, weight=1)
        ttk.Label(f, text=text('title'), style='Title.TLabel').grid(row=0, column=0, columnspan=2, sticky='w')
        self.about = ttk.Label(f, text=text('about').replace('\n', ' '), style='Soft.TLabel', justify='left')
        self.about.grid(row=1, column=0, columnspan=2, sticky='ew', pady=(6, 8))
        self.paths, self.marks, self.entries, self.inputs = {}, {}, {}, []
        for k, key in enumerate(('step3', 'step4', 'folder')):
            ttk.Label(f, text=text(key), style='Name.TLabel').grid(row=3 * k + 2, column=0, sticky='w', pady=(12, 3))
            v = self.paths[key] = tk.StringVar(); v.trace_add('write', lambda *_: self.check())
            e = self.entries[key] = ttk.Entry(f, textvariable=v, width=64); e.grid(row=3 * k + 3, column=0, sticky='ew', ipady=3)
            b = ttk.Button(f, text=text('browse'), command=lambda key=key: self.browse(key)); b.grid(row=3 * k + 3, column=1, padx=(8, 0), sticky='ns')
            self.marks[key] = ttk.Label(f, style='Bad.TLabel'); self.marks[key].grid(row=3 * k + 4, column=0, columnspan=2, sticky='w')
            self.inputs += [e, b]
        self.merge = tk.BooleanVar()
        self.box = ttk.Checkbutton(f, text=text('inside', travail.MOD), variable=self.merge); self.box.grid(row=11, column=0, columnspan=2, sticky='w', pady=(4, 0))
        self.bar = ttk.Progressbar(f, maximum=1000); self.bar.grid(row=12, column=0, columnspan=2, sticky='ew', pady=(18, 6))
        self.status = ttk.Label(f, text=text('searching'), style='Soft.TLabel', justify='left'); self.status.grid(row=13, column=0, columnspan=2, sticky='ew')
        row = ttk.Frame(f); row.grid(row=14, column=0, columnspan=2, sticky='e', pady=(16, 0))
        self.open = ttk.Button(row, text=text('open'), command=self.show)
        self.go = ttk.Button(row, text=text('create'), command=self.press, state='disabled', style='Go.TButton'); self.go.pack(side='right', ipadx=10, ipady=3)
        f.bind('<Configure>', lambda e: [w.configure(wraplength=max(200, f.winfo_width() - 50)) for w in (self.about, self.status)])
        root.protocol('WM_DELETE_WINDOW', self.close)
        self.found = False; self.check()
        threading.Thread(target=self.search, daemon=True).start(); root.after(50, self.listen)

    # Dans l'autre fil : seulement des messages, jamais un appel a la fenetre.
    def search(self):
        try:
            three, four = dossiers.find_game(3), dossiers.find_game(4)
            self.news.put(('found', three, four, dossiers.find_mods(three or '') or HOME))
        except Exception: self.news.put(('found', None, None, HOME))

    def work(self, *job):
        def step(what, done, total):
            if self.stop.is_set(): raise Cancelled
            self.news.put(('step', what, done, total))
        try: self.news.put(('done', *travail.create(*job, step)))
        except Cancelled: self.news.put(('cancelled', text('cancelled')))
        except Stop as e: self.news.put(('failed', str(e)))
        except Exception: self.news.put(('failed', text('error') + '\n' + traceback.format_exc(limit=-4)))

    def listen(self):
        while True:
            try: what, *a = self.news.get_nowait()
            except queue.Empty: break
            if what == 'found':
                self.found = True
                for key, v in zip(('step3', 'step4', 'folder'), a):
                    if v and not self.paths[key].get(): self.paths[key].set(v)
                self.check()
                for e in self.entries.values(): e.xview_moveto(1)                # la fin du chemin est la plus utile
            elif what == 'step': self.bar['value'] = self.share(*a); self.say('%s...' % a[0])
            else:
                self.busy = False
                if self.closing: self.root.destroy(); return
                if what == 'done': self.out = a[0]; self.bar['value'] = 1000; self.open.pack(side='right', padx=(0, 8), ipadx=10, ipady=3)
                else: self.bar['value'] = 0
                self.check(); self.say(a[-1], {'done': 'Good', 'failed': 'Bad'}.get(what, 'Soft'))
        self.root.after(50, self.listen)

    @staticmethod
    def share(what, done, total):
        """Part du travail deja faite, sur 1000 : la conversion est le plus long."""
        parts = {text('reading', 3): (0, 80), text('reading', 4): (80, 200), text('sounds'): (200, 300), text('converting'): (300, 1000)}
        a, b = parts[what]; return a + (b - a) * done / max(total, 1)

    def say(self, words, style='Soft'): self.status.configure(text=words, style=style + '.TLabel')

    def roots(self): return [dossiers.game_root(self.paths['step%d' % n].get(), n) if self.paths['step%d' % n].get().strip() else None for n in (3, 4)]

    def check(self):
        if self.busy: return
        roots = self.roots(); folder = self.paths['folder'].get().strip()
        for n, r in zip((3, 4), roots): self.marks['step%d' % n].configure(text='' if r or not self.paths['step%d' % n].get().strip() else text('wrong', n))
        has = bool(folder and travail.mod_in(folder))
        if not has: self.merge.set(False)
        self.box.configure(state='normal' if has else 'disabled')
        ok = all(roots) and bool(folder)
        self.go.configure(text=text('create'), state='normal' if ok else 'disabled')
        for w in self.inputs: w.configure(state='normal')
        if self.found: self.say(text('ready' if ok else 'choose'))

    def browse(self, key):
        path = filedialog.askdirectory(parent=self.root, title=text(key), initialdir=self.paths[key].get() or os.path.expanduser('~'), mustexist=key != 'folder')
        if not path: return
        self.paths[key].set(os.path.normpath(path))
        root = self.roots()[0] if key == 'step3' else None
        if root and self.paths['folder'].get() == HOME:                          # le dossier Mods est souvent a cote du jeu
            self.paths['folder'].set(dossiers.find_mods(root) or HOME); self.entries['folder'].xview_moveto(1)
        self.entries[key].xview_moveto(1)

    def press(self):
        if self.busy: self.stop.set(); self.go.configure(state='disabled'); return
        roots = self.roots(); folder = os.path.abspath(os.path.expanduser(self.paths['folder'].get().strip()))
        self.busy = True; self.stop.clear(); self.open.pack_forget()
        for w in self.inputs + [self.box]: w.configure(state='disabled')
        self.go.configure(text=text('cancel'))
        threading.Thread(target=self.work, args=(*roots, folder, travail.mod_in(folder) if self.merge.get() else None), daemon=True).start()

    def show(self):
        folder = os.path.dirname(self.out)
        if sys.platform == 'win32': os.startfile(folder); return
        env = dict(os.environ)                     # PyInstaller change LD_LIBRARY_PATH : les programmes du systeme n'en veulent pas
        if 'LD_LIBRARY_PATH_ORIG' in env: env['LD_LIBRARY_PATH'] = env['LD_LIBRARY_PATH_ORIG']
        elif getattr(sys, 'frozen', False): env.pop('LD_LIBRARY_PATH', None)
        try: subprocess.Popen(['xdg-open', folder], env=env)
        except OSError: self.say(self.out)

    def close(self):
        if not self.busy: self.root.destroy(); return
        self.closing = True; self.stop.set(); self.go.configure(state='disabled')


def main():
    if sys.platform == 'win32':
        import ctypes
        try: ctypes.windll.shcore.SetProcessDpiAwareness(1)                      # texte net sur les ecrans agrandis
        except (AttributeError, OSError): pass
    root = tk.Tk(); Window(root)
    if os.environ.get('EMOTIONS_ESSAI'): root.after(4000, root.destroy)           # essai.py : la fenetre s'ouvre, puis se ferme
    root.mainloop()
    return 0
