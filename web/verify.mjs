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
const lamp = () => page.getByRole('listitem').filter({ hasText: 'New lamp' });
await step('spend, killed straight after', async () => { await spend(page, '12.34', 'New lamp'); await shut(true); page = await open(f1); await showActivity(page); await lamp().waitFor(); return lamp().count(); });
await step('shift-click on a tab', async () => { await page.getByRole('link', { name: 'Budget', exact: true }).click({ modifiers: ['Shift'] }); await sleep(2500); desktop('1-shift'); return [browser.contexts()[0].pages().length, page.url()]; });
await step('link to a website, tapped and shift-tapped', async () => { await page.goto(new URL('#/private', page.url()).href); await page.getByText('More ways to check').click(); await sleep(500); desktop('2-smallprint'); const link = page.getByRole('link', { name: 'sends Microsoft some technical data' }); await link.click(); await sleep(3000); await link.click({ modifiers: ['Shift'] }); await sleep(3000); desktop('3-website'); return [browser.contexts()[0].pages().length, page.url(), ps("Get-Process msedge | ? MainWindowTitle | % MainWindowTitle")]; });
await step('how it works', async () => { await page.goto(new URL('#/how', page.url()).href); await page.getByText('Your device').scrollIntoViewIfNeeded(); await sleep(500); desktop('4-how'); return 'shot'; });
await step('connections the app makes', async () => ps(`$ids=(Get-Process msedgewebview2,BudgetLedger.Windows).Id; $c=@(Get-NetTCPConnection -EA 0 | ? { $ids -contains $_.OwningProcess -and $_.RemoteAddress -notmatch '^(127|::|0)' } | % { "$($_.State) $($_.RemoteAddress):$($_.RemotePort)" }); "$($ids.Count) processes, $($c.Count) connections: $c"; exit 0`));
await step('no WebView2', async () => { await shut(); console.log('   ', ps("reg add 'HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge\\WebView2\\BrowserExecutableFolder' /v BudgetLedger.Windows.exe /d 'C:\\none' /f")); app = spawn(exe, { env: { ...process.env, LOCALAPPDATA: newFolder() } }); let code = 'still open'; app.on('exit', (c) => { code = c; }); await sleep(5000); desktop('5-no-webview'); ps("(New-Object -ComObject WScript.Shell).SendKeys('{ENTER}')"); await sleep(5000); desktop('6-after-ok'); return code; });
process.exit(0);
