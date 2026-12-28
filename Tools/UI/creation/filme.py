# filme la page image par image : filme.py index.html dossier animation rareté durée_avant_carte
import http.server,sys,subprocess,threading,os,tempfile
page,out,mode,rar,T=sys.argv[1:6]; os.makedirs(out,exist_ok=True); fini=threading.Event()
JS='''<script>addEventListener('load',async()=>{const w=m=>new Promise(r=>setTimeout(r,m));await w(4000);const cv=document.querySelector('canvas');
for(let n=0;n<195;n++){essai(MODE,RAR,n/30/DUREE);const b=await new Promise(r=>cv.toBlob(r,'image/jpeg',.95));await fetch('/f'+n,{method:'POST',body:b})}await fetch('/fini',{method:'POST',body:'x'})})</script>'''.replace('MODE',mode).replace('RAR',rar).replace('DUREE',T)
class H(http.server.BaseHTTPRequestHandler):
    def log_message(s,*a): pass
    def do_GET(s):
        b=open(page,encoding='utf-8').read().replace('</body>',JS+'</body>').encode() if s.path=='/' else b''
        s.send_response(200); s.send_header('Content-Type','text/html; charset=utf-8'); s.send_header('Content-Length',str(len(b))); s.end_headers(); s.wfile.write(b)
    def do_POST(s):
        d=s.rfile.read(int(s.headers['Content-Length']))
        if s.path=='/fini': fini.set()
        else: open(f'{out}/{int(s.path[2:]):04d}.jpg','wb').write(d)
        s.send_response(200); s.send_header('Content-Length','0'); s.end_headers()
v=http.server.ThreadingHTTPServer(('127.0.0.1',0),H); threading.Thread(target=v.serve_forever,daemon=True).start()
with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t:
    p=subprocess.Popen([r'C:\Program Files\Google\Chrome\Application\chrome.exe','--headless=new','--user-data-dir='+t,'--no-first-run','--window-size=1300,1000',f'http://127.0.0.1:{v.server_port}/'],stderr=subprocess.DEVNULL)
    ok=fini.wait(100); p.terminate(); p.wait()
print('OK' if ok else 'TROP LONG',len(os.listdir(out)))
