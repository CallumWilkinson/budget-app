// Throwaway: uses the real Windows app like a person would, and tries to break it.
import { chromium } from '@playwright/test';
import { execFileSync, execSync, spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, writeFileSync, chmodSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { setTimeout as sleep } from 'node:timers/promises';
import { bankFile, chooseBankFile, spend, showActivity, openBackups } from './e2e/without-server.ts';
mkdirSync('shots', { recursive: true });
const exe = resolve('../artifacts/windows/BudgetLedger.Windows.exe');
const ps = (c) => { try { return execFileSync('powershell', ['-NoProfile', '-Command', c], { encoding: 'utf8', timeout: 40000 }).trim(); } catch (e) { return 'PSFAIL ' + String(e.stdout) + String(e.stderr).slice(0, 300); } };
const desktop = (n) => ps(`Add-Type -A System.Windows.Forms,System.Drawing; $b=[System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $i=New-Object System.Drawing.Bitmap $b.Width,$b.Height; [System.Drawing.Graphics]::FromImage($i).CopyFromScreen(0,0,0,0,$i.Size); $i.Save('${resolve('shots')}\\${n}.png')`);
const newFolder = () => mkdtempSync(join(tmpdir(), 'v-'));
let app, browser;
async function open(folder, click = true) {
  app = spawn(exe, { env: { ...process.env, LOCALAPPDATA: folder } });
  for (let i = 0; i < 40; i++) {
    browser = await chromium.connectOverCDP('http://127.0.0.1:9222', { timeout: 5000 }).catch(() => undefined);
    const page = browser?.contexts()[0]?.pages()[0];
    if (page) {
      page.setDefaultTimeout(8000);
      page.on('pageerror', (e) => console.log('   PAGE ERROR', e.message));
      if (click) { await page.getByRole('link', { name: /^(Go to the app|Spending)$/ }).first().click(); }
      return page;
    }
    await browser?.close(); await sleep(400);
  }
  throw new Error('never opened');
}
async function shut(force) {
  const gone = new Promise((r) => app.on('exit', r));
  if (!force) await browser.close();
  execSync(`taskkill ${force ? '/f' : ''} /pid ${app.pid}`); await gone; await sleep(1500);
}
async function step(name, run) {
  const t = Date.now();
  try { console.log('STEP', name, '->', JSON.stringify(await run()), Date.now() - t, 'ms'); }
  catch (e) { console.log('STEP', name, '-> FAILED', String(e).slice(0, 500)); desktop('fail-' + name.replace(/\W+/g, '-')); }
}
const text = (page) => page.locator('main').innerText();
const f1 = newFolder(); const file1 = join(f1, 'Budget Ledger', 'budget.txt');
let page;
await step('open a new app', async () => { page = await open(f1); await page.getByText('Went out').waitFor(); desktop('1-open'); return page.url(); });
await step('second start', async () => { const second = spawn(exe, { env: { ...process.env, LOCALAPPDATA: f1 } }); await sleep(3000); desktop('2-second'); const n = ps('(Get-Process BudgetLedger.Windows).Count'); second.kill(); return n; });
await step('spend, killed straight after', async () => { await spend(page, '12.34', 'New lamp'); await shut(true); page = await open(f1); await showActivity(page); return page.getByRole('listitem').filter({ hasText: 'New lamp' }).count(); });
await step('save tapped twice', async () => { await page.getByRole('link', { name: 'Add an entry' }).click(); await page.getByLabel('Amount', { exact: true }).fill('5'); await page.getByLabel('Envelope').selectOption('Groceries'); await page.getByLabel('Description').fill('Twice'); await page.getByRole('button', { name: 'Save' }).dblclick(); await sleep(1500); await showActivity(page); return page.getByRole('listitem').filter({ hasText: 'Twice' }).count(); });
await step('reload halfway', async () => { await page.getByRole('link', { name: 'Add an entry' }).click(); await page.reload(); await page.getByLabel('Amount', { exact: true }).waitFor(); return page.url(); });
await step('zero and huge', async () => { for (const a of ['0', '99999999999999999999']) { await page.getByLabel('Amount', { exact: true }).fill(a); await page.getByLabel('Envelope').selectOption('Groceries'); await page.getByRole('button', { name: 'Save' }).click(); await sleep(800); console.log('   ', a, (await text(page)).replace(/\s+/g, ' ').slice(-160)); } return 'ok'; });
await step('backup page and a real download', async () => { await openBackups(page); await page.getByRole('button', { name: 'Download a copy' }).click(); await sleep(2500); desktop('3-backup'); return (await text(page)).slice(0, 700); });
await step('file locked by another program', async () => { const holder = spawn('powershell', ['-NoProfile', '-Command', `$f=[IO.File]::Open('${file1}','Open','ReadWrite','None'); Start-Sleep 12`]); await sleep(4000); await page.getByRole('link', { name: 'Activity', exact: true }).click(); await sleep(3000); const t = (await text(page)).slice(0, 200); desktop('4-locked'); await sleep(7000); holder.kill(); await page.reload(); await showActivity(page); return [t, await page.getByRole('listitem').filter({ hasText: 'New lamp' }).count()]; });
await step('dark', async () => { await page.emulateMedia({ colorScheme: 'dark' }); desktop('5-dark'); await page.emulateMedia({ colorScheme: null }); return 'shot'; });
await step('damaged file', async () => { await shut(); const good = readFileSync(file1, 'utf8'); writeFileSync(file1, good.slice(0, -40)); page = await open(f1, false); await sleep(4000); await page.getByRole('link', { name: /^(Go to the app|Spending)$/ }).first().click().catch(() => {}); await sleep(1500); desktop('6-damaged'); const t = (await page.locator('body').innerText()).slice(0, 400); await shut(); writeFileSync(file1, good); page = await open(f1); await showActivity(page); return [t, await page.getByRole('listitem').filter({ hasText: 'New lamp' }).count()]; });
await step('connections the app makes', async () => ps(`$ids=(Get-Process msedgewebview2,BudgetLedger.Windows).Id; Get-NetTCPConnection -State Established,SynSent -EA 0 | ? { $ids -contains $_.OwningProcess -and $_.RemoteAddress -notmatch '^(127|::1)' } | % { "$($_.RemoteAddress):$($_.RemotePort)" }`));
await step('no internet', async () => { await shut(); const webview = ps(`(Get-ChildItem 'C:/Program Files (x86)/Microsoft/EdgeWebView/Application/*/msedgewebview2.exe')[-1].FullName`); console.log('   ', ps(`New-NetFirewallRule -DisplayName block1 -Direction Outbound -Action Block -Program '${webview}' | Out-Null; New-NetFirewallRule -DisplayName block2 -Direction Outbound -Action Block -Program '${exe}' | Out-Null; 'blocked'`)); const f2 = newFolder(); page = await open(f2); await page.getByText('Went out').waitFor(); await page.getByRole('link', { name: 'Add my bank transaction history' }).click(); await chooseBankFile(page, bankFile); desktop('7-offline'); return (await text(page)).replace(/\s+/g, ' ').slice(0, 300); });
await step('same bank file again', async () => { await page.getByRole('link', { name: 'Add my bank transaction history' }).first().click(); await page.getByLabel('CSV file').setInputFiles({ name: 'b.csv', mimeType: 'text/csv', buffer: Buffer.from(bankFile) }); await sleep(1500); return (await text(page)).replace(/\s+/g, ' ').slice(0, 400); });
await step('private page', async () => { await page.goto(new URL('#/private', page.url()).href); await sleep(1000); desktop('8-private'); return (await text(page)).slice(-900); });
await step('website link', async () => { const link = page.locator('a[href^="https://"]').first(); const href = await link.getAttribute('href'); await link.click(); await sleep(4000); desktop('9-link'); return [href, page.url()]; });
await step('budget has no .new file left', async () => ps(`Get-ChildItem '${join(f1, 'Budget Ledger')}' | % Name`));
await shut(); process.exit(0);
