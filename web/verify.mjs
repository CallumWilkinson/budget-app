
import { execFileSync, execSync, spawn } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { setTimeout as sleep } from 'node:timers/promises';
mkdirSync('shots', { recursive: true });
const exe = resolve('../artifacts/windows/BudgetLedger.Windows.exe');
const ps = (c) => { try { return execFileSync('powershell', ['-NoProfile', '-Command', c], { encoding: 'utf8', timeout: 40000 }).trim(); } catch (e) { return 'PSFAIL ' + String(e.stderr).slice(0, 300); } };
const desktop = (n) => ps(`Add-Type -A System.Windows.Forms,System.Drawing; $b=[System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $i=New-Object System.Drawing.Bitmap $b.Width,$b.Height; [System.Drawing.Graphics]::FromImage($i).CopyFromScreen(0,0,0,0,$i.Size); $i.Save('${resolve('shots')}\\${n}.png')`);

const bad = mkdtempSync(join(tmpdir(), 'v-')); writeFileSync(join(bad, 'Budget Ledger'), 'a file where the folder should be');
const app = spawn(exe, { env: { ...process.env, LOCALAPPDATA: bad } }); let code = 'still open'; app.on('exit', (c) => { code = c; });
await sleep(4000); desktop('1-bad-folder'); console.log('STEP asks to close first:', code); execSync(`taskkill /pid ${app.pid}`); await sleep(3000); desktop('2-after'); console.log('STEP then', code);
process.exit(0);
