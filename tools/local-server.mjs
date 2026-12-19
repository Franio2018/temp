// Lokalny serwer dla repliki (baza w pamięci). Użycie: node tools/local-server.mjs <folder repliki> [port]
import {DatabaseSync} from 'node:sqlite'
import {readFileSync} from 'node:fs'
import {createServer} from 'node:http'
import {join, resolve} from 'node:path'
import {pathToFileURL} from 'node:url'
const dir = resolve(process.argv[2]), port = Number(process.argv[3] || 8787)
const worker = (await import(pathToFileURL(join(dir, 'worker/index.js')))).default
const db = new DatabaseSync(':memory:')
for (const f of ['0001_runs.sql', '0002_traps.sql']) db.exec(readFileSync(join(dir, 'drizzle', f), 'utf8'))
const env = {DB: {prepare: q => ({bind: (...a) => ({first: async () => db.prepare(q).get(...a), run: async () => db.prepare(q).run(...a)})})}}
createServer(async (req, res) => {
  const chunks = []; for await (const c of req) chunks.push(c)
  const body = ['GET', 'HEAD'].includes(req.method) ? undefined : Buffer.concat(chunks)
  const r = await worker.fetch(new Request(`http://localhost:${port}${req.url}`, {method: req.method, headers: req.headers, body}), env)
  const h = Object.fromEntries(r.headers)
  // Lokalnie działamy po HTTP, więc ciasteczko nie może mieć atrybutu Secure.
  if (h['set-cookie']) h['set-cookie'] = h['set-cookie'].replace('; Secure', '')
  res.writeHead(r.status, h); res.end(Buffer.from(await r.arrayBuffer()))
  const run = db.prepare('SELECT solved, loss, answer FROM runs ORDER BY rowid DESC LIMIT 1').get()
  console.log(req.method, req.url, r.status, JSON.stringify(run))
}).listen(port, '127.0.0.1', () => console.log(`http://localhost:${port}/`))
