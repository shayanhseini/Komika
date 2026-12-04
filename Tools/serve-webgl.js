'use strict';

const http = require('http');
const fs = require('fs');
const path = require('path');

const root = path.resolve(process.argv[2] || '.');
const port = Number(process.argv[3] || 8088);

function contentType(file) {
  if (file.endsWith('.wasm') || file.endsWith('.wasm.unityweb')) return 'application/wasm';
  if (file.endsWith('.js') || file.endsWith('.js.unityweb')) return 'application/javascript; charset=utf-8';
  if (file.endsWith('.html')) return 'text/html; charset=utf-8';
  if (file.endsWith('.json')) return 'application/json; charset=utf-8';
  if (file.endsWith('.css')) return 'text/css; charset=utf-8';
  if (file.endsWith('.png')) return 'image/png';
  if (file.endsWith('.svg')) return 'image/svg+xml';
  return 'application/octet-stream';
}

const server = http.createServer((request, response) => {
  const pathname = decodeURIComponent(new URL(request.url, 'http://127.0.0.1').pathname);
  const requested = pathname === '/' ? '/index.html' : pathname;
  const file = path.resolve(root, '.' + requested);
  const relative = path.relative(root, file);
  if (relative.startsWith('..') || path.isAbsolute(relative)) {
    response.writeHead(403).end('Forbidden');
    return;
  }

  fs.stat(file, (statError, stats) => {
    if (statError || !stats.isFile()) {
      response.writeHead(404).end('Not found');
      return;
    }

    const headers = {
      'Content-Type': contentType(file),
      'Cache-Control': 'no-store',
      'Access-Control-Allow-Origin': '*'
    };
    if (file.endsWith('.unityweb')) headers['Content-Encoding'] = 'br';
    response.writeHead(200, headers);
    fs.createReadStream(file).pipe(response);
  });
});

server.listen(port, '127.0.0.1', () => {
  console.log(`Komika WebGL: http://127.0.0.1:${port}`);
  if (process.argv.includes('--self-test')) {
    http.get(`http://127.0.0.1:${port}/`, (response) => {
      let html = '';
      response.setEncoding('utf8');
      response.on('data', (chunk) => { html += chunk; });
      response.on('end', () => {
        const valid = response.statusCode === 200
          && html.includes('id="license-gate"')
          && html.includes("productSlug: 'komika'")
          && html.includes("import('./dronevision/unity-bridge.js");
        console.log(valid ? 'WebGL license gate self-test: OK' : 'WebGL license gate self-test: FAILED');
        server.close(() => { process.exitCode = valid ? 0 : 1; });
      });
    }).on('error', (error) => {
      console.error(error);
      server.close(() => { process.exitCode = 1; });
    });
  }
});
