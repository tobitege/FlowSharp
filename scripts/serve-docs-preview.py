"""Local preview server for docs/ (markdown rendered as HTML)."""
import http.server
import os
import socketserver
from urllib.parse import unquote

import markdown

DOCS = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "docs")
PORT = 8766

HTML_WRAP = """<!DOCTYPE html>
<html><head>
<meta charset="utf-8">
<title>{title}</title>
<style>
body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Helvetica, Arial, sans-serif; max-width: 960px; margin: 2rem auto; padding: 0 1.5rem; line-height: 1.6; color: #1f2328; }}
img {{ max-width: 100%; height: auto; }}
pre {{ background: #f6f8fa; padding: 1rem; overflow: auto; border-radius: 6px; }}
code {{ background: #f6f8fa; padding: 0.2em 0.4em; border-radius: 4px; }}
a {{ color: #0969da; }}
table {{ border-collapse: collapse; }}
th, td {{ border: 1px solid #d0d7de; padding: 6px 13px; }}
</style>
</head><body>{body}</body></html>
"""


class DocsHandler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=DOCS, **kwargs)

    def do_GET(self):
        path = unquote(self.path.split("?", 1)[0])
        if path in ("", "/"):
            path = "/index.md"
        rel = path.lstrip("/")
        fs_path = os.path.join(DOCS, rel.replace("/", os.sep))
        if rel.endswith(".md") and os.path.isfile(fs_path):
            with open(fs_path, encoding="utf-8") as handle:
                text = handle.read()
            if text.startswith("---"):
                parts = text.split("---", 2)
                if len(parts) >= 3:
                    text = parts[2].lstrip("\n")
            body = markdown.markdown(text, extensions=["extra", "tables", "fenced_code"])
            html = HTML_WRAP.format(title=os.path.basename(rel), body=body)
            payload = html.encode("utf-8")
            self.send_response(200)
            self.send_header("Content-type", "text/html; charset=utf-8")
            self.send_header("Content-Length", str(len(payload)))
            self.end_headers()
            self.wfile.write(payload)
            return
        return super().do_GET()


if __name__ == "__main__":
    with socketserver.TCPServer(("127.0.0.1", PORT), DocsHandler) as httpd:
        print(f"Serving {DOCS} at http://127.0.0.1:{PORT}/", flush=True)
        httpd.serve_forever()
