import fs from 'fs';
import path from 'path';
import { FS, MPQ } from '@wowserhq/stormjs';
let casclib = null; try { casclib = (await import('@jamiephan/casclib')).default; } catch { /* CASC tuỳ chọn */ }

const CASC_PREFIXES = [
  'war3.w3mod:',
  'war3.w3mod:_locales\\enus.w3mod:',
  'war3.w3mod:_deprecated.w3mod:',
  ''
];

export class AssetResolver {
  constructor({
    rootDir = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '',
    w3xFile = 'VLKT v2.396.w3x',
    dataPackDir = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/VLKT23_Data_Pack',
    cascDir = process.env.VLKT_CASC || 'D:/Downloads/FullW3Upload/Warcraft III'
  } = {}) {
    this.rootDir = rootDir;
    this.w3xFile = w3xFile;
    this.dataPackDir = dataPackDir;
    this.cascDir = cascDir;
    this.mpq = null;
    this.casc = null;
    this.dataPackMap = new Map();
    this.missing = new Set();
    this.stats = { w3x: 0, dataPack: 0, casc: 0, miss: 0 };
  }

  async open() {
    if (!FS.analyzePath('/vlkt_root').exists) {
      FS.mkdir('/vlkt_root');
      FS.mount(FS.filesystems.NODEFS, { root: this.rootDir }, '/vlkt_root');
    }
    this.mpq = await MPQ.open(`/vlkt_root/${this.w3xFile}`, 'r');

    // Index VLKT23_Data_Pack case-insensitively
    if (fs.existsSync(this.dataPackDir)) {
      const walk = (dir, rel = '') => {
        for (const ent of fs.readdirSync(dir, { withFileTypes: true })) {
          const full = path.join(dir, ent.name);
          const relPath = rel ? `${rel}\\${ent.name}` : ent.name;
          if (ent.isDirectory()) walk(full, relPath);
          else {
            const key = relPath.toLowerCase();
            this.dataPackMap.set(key, full);
            // Also index basename for loose textures in VLKT23_Data_Pack root
            if (!rel && !this.dataPackMap.has(ent.name.toLowerCase())) {
              this.dataPackMap.set(ent.name.toLowerCase(), full);
            }
          }
        }
      };
      walk(this.dataPackDir);
    }

    // Open WC3 CASC storage if available
    if (casclib && fs.existsSync(this.cascDir)) {
      try {
        this.casc = await casclib.Storage.open(this.cascDir);
      } catch (err) {
        console.warn('[archive] Warning: CASC open failed:', err.message);
      }
    }
  }

  readFromMpq(filePath) {
    if (!this.mpq) return null;
    const norm = filePath.replace(/\//g, '\\');
    try {
      const f = this.mpq.openFile(norm);
      const data = f.read();
      f.close();
      return Buffer.from(data);
    } catch {
      return null;
    }
  }

  readFromDataPack(filePath) {
    const key = filePath.replace(/\//g, '\\').toLowerCase();
    const hit = this.dataPackMap.get(key) || this.dataPackMap.get(path.win32.basename(key));
    if (hit && fs.existsSync(hit)) {
      return fs.readFileSync(hit);
    }
    return null;
  }

  readFromCasc(filePath) {
    if (!this.casc) return null;
    const norm = filePath.replace(/\//g, '\\');
    for (const prefix of CASC_PREFIXES) {
      try {
        const f = this.casc.openFile(prefix + norm);
        const buf = f.readAll();
        f.close();
        if (buf && buf.length > 0) return Buffer.from(buf);
      } catch {
        // try next prefix
      }
    }
    return null;
  }

  /**
   * Read an asset following priority: w3x -> data pack -> CASC
   */
  read(filePath, { trackMissing = true } = {}) {
    if (!filePath) return null;
    const d1 = this.readFromMpq(filePath);
    if (d1) { this.stats.w3x++; return { buffer: d1, source: 'w3x', resolvedPath: filePath }; }

    const d2 = this.readFromDataPack(filePath);
    if (d2) { this.stats.dataPack++; return { buffer: d2, source: 'dataPack', resolvedPath: filePath }; }

    const d3 = this.readFromCasc(filePath);
    if (d3) { this.stats.casc++; return { buffer: d3, source: 'casc', resolvedPath: filePath }; }

    if (trackMissing) {
      this.stats.miss++;
      this.missing.add(filePath);
    }
    return null;
  }

  /**
   * Resolve model path (.mdl -> .mdx, variation fallback name0.mdx)
   */
  readModel(modelPath, variation = -1) {
    if (!modelPath || modelPath === '_') return null;
    const base = modelPath.replace(/\.md[lx]$/i, '');
    const candidates = [];
    if (variation >= 0) {
      candidates.push(`${base}${variation}.mdx`, `${base}0.mdx`, `${base}.mdx`);
    } else {
      candidates.push(`${base}.mdx`, `${base}0.mdx`);
    }
    for (const c of candidates) {
      const res = this.read(c, { trackMissing: false });
      if (res) return res;
    }
    this.stats.miss++;
    this.missing.add(modelPath);
    return null;
  }

  listMpqFiles() {
    const lf = this.readFromMpq('(listfile)');
    if (!lf) return [];
    return lf.toString('latin1').split(/\r?\n/).filter(Boolean);
  }

  close() {
    try { this.mpq?.close(); } catch {}
    try { this.casc?.close(); } catch {}
  }
}
