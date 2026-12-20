import fs from 'node:fs';
import path from 'node:path';
import {randomUUID} from 'node:crypto';

// Stage complete bytes beside the destination. A hard link publishes a new file
// without ever replacing an existing path; rename is only for checked updates.
export function saveDefinition(dir, file, key, id, object, previous = null) {
  if (!/^[a-z0-9_-]+\.json$/i.test(file) || !Object.hasOwn(object, key) || object[key] !== id)
    throw new Error(`Sai định danh ${key}: ${id}`);
  if (fs.lstatSync(dir).isSymbolicLink()) throw new Error('Không ghi qua liên kết');
  const dest = path.join(dir, file);
  const lock = dest + '.lock';
  const temp = dest + '.' + randomUUID() + '.tmp';
  const data = JSON.stringify(object, null, 2) + '\n';
  if (JSON.parse(data)[key] !== id) throw new Error('Sai định danh sau serialize');
  const fd = fs.openSync(lock, 'wx');
  let staged = false;
  try {
    const out = fs.openSync(temp, 'wx');
    staged = true;
    try { fs.writeFileSync(out, data); fs.fsyncSync(out); } finally { fs.closeSync(out); }
    if (previous === null) {
      try { fs.linkSync(temp, dest); }
      catch (error) {
        // Some Windows sandboxes and filesystems do not permit hard links.
        if (!['EPERM', 'ENOTSUP', 'EOPNOTSUPP'].includes(error.code)) throw error;
        fs.copyFileSync(temp, dest, fs.constants.COPYFILE_EXCL);
      }
    }
    else {
      if (!fs.readdirSync(dir).includes(file) || !fs.lstatSync(dest).isFile()) throw new Error('Sai đường dẫn: ' + file);
      const original = fs.readFileSync(dest, 'utf8');
      if (JSON.parse(original)[key] !== id || original !== previous) throw new Error('Dữ liệu đã thay đổi: ' + file);
      const backup = dest + '.' + randomUUID() + '.bak';
      fs.writeFileSync(backup, original, {flag:'wx', flush:true});
      if (fs.readFileSync(backup, 'utf8') !== original) throw new Error('Backup không khớp');
      fs.renameSync(temp, dest);
      staged = false;
      console.info('Backup:', backup);
    }
    return dest;
  } finally {
    fs.closeSync(fd);
    try { if (staged) fs.unlinkSync(temp); } finally { fs.unlinkSync(lock); }
  }
}
