
import { chromium } from '@playwright/test';
import { execFileSync, execSync, spawn } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { setTimeout as sleep } from 'node:timers/promises';
import { chooseBankFile, showActivity } from './e2e/without-server.ts';
mkdirSync('shots', { recursive: true });
const exe = resolve('../artifacts/windows/BudgetLedger.Windows.exe');
const ps = (c) => { try { return execFileSync('powershell', ['-NoProfile', '-Command', c], { encoding: 'utf8', timeout: 40000 }).trim(); } catch (e) { return 'PSFAIL ' + String(e.stderr).slice(0, 300); } };
const desktop = (n) => ps(`Add-Type -A System.Windows.Forms,System.Drawing; $b=[System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $i=New-Object System.Drawing.Bitmap $b.Width,$b.Height; [System.Drawing.Graphics]::FromImage($i).CopyFromScreen(0,0,0,0,$i.Size); $i.Save('${resolve('shots')}\\${n}.png')`);
// 1. a folder that can't be used
const bad = mkdtempSync(join(tmpdir(), 'v-')); mkdirSync(join(bad, 'Budget Ledger')); writeFileSync(join(bad, 'Budget Ledger', 'Browser'), 'a file where the folder should be');
let app = spawn(exe, { env: { ...process.env, LOCALAPPDATA: bad } }); let code = 'still open'; app.on('exit', (c) => { code = c; });
await sleep(5000); desktop('1-bad-folder'); ps("$w=New-Object -ComObject WScript.Shell; $w.AppActivate([char]87+'e couldn'+[char]39+'t create the data directory'); Start-Sleep 1; $w.SendKeys('{ENTER}'); Start-Sleep 4"); desktop('1b-after'); ps("(New-Object -ComObject WScript.Shell).SendKeys('{ENTER}')"); await sleep(4000); console.log('STEP bad folder, exit code', code); try { execSync(`taskkill /f /pid ${app.pid}`, { stdio: 'ignore' }); } catch {}
// 2. a big budget
const folder = mkdtempSync(join(tmpdir(), 'v-'));
app = spawn(exe, { env: { ...process.env, LOCALAPPDATA: folder } });
let page; for (let i = 0; i < 40 && !page; i++) { const b = await chromium.connectOverCDP('http://127.0.0.1:9222', { timeout: 5000 }).catch(() => undefined); page = b?.contexts()[0]?.pages()[0]; await sleep(400); }
page.setDefaultTimeout(90000);
await page.getByRole('link', { name: /^(Go to the app|Spending)$/ }).first().click();
for (let part = 0; part < 6; part++) {
  const rows = ['Date,Description,Amount']; for (let i = 0; i < 1500; i++) rows.push(`${String(1 + (i % 28)).padStart(2, '0')}/${String(1 + (i % 11)).padStart(2, '0')}/${2021 + part},SHOP ${i % 200} BRISBANE AU,-${(i % 90) + 1}.${String(i % 100).padStart(2, '0')}`);
  await page.getByRole('link', { name: 'Spending', exact: true }).click(); await page.getByRole('link', { name: 'Add my bank transaction history' }).first().click();
  const t = Date.now(); await chooseBankFile(page, rows.join('\n')); console.log('STEP added', (part + 1) * 1500, 'rows in', Date.now() - t, 'ms, file is', statSync(join(folder, 'Budget Ledger', 'budget.txt')).size, 'bytes');
}
for (let i = 0; i < 3; i++) {
  await page.getByRole('link', { name: 'Activity', exact: true }).click(); await page.getByRole('link', { name: 'Add an entry' }).click();
  await page.getByLabel('Amount', { exact: true }).fill('1.00'); await page.getByLabel('Envelope').selectOption({ index: 1 }); await page.getByLabel('Description').fill('One more');
  const t = Date.now(); await page.getByRole('button', { name: 'Save' }).click(); await page.getByText('Saved.').waitFor(); console.log('STEP saved one more in', Date.now() - t, 'ms');
}
desktop('2-big'); execSync(`taskkill /f /pid ${app.pid}`); process.exit(0);
