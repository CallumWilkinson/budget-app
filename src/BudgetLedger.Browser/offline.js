// Keeps a copy of the app in the browser, so that it opens without the internet.
// scripts/build_browser.sh writes files.js, which names every file and a version that changes when any of them does.
importScripts('files.js');

// Another app at the same address, such as another GitHub Pages project, has its own copies.
const name = 'budget-ledger-';

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(name + self.version).then((copy) =>
      // "reload" skips what the browser remembers, which could mix files of two versions.
      copy.addAll(self.files.map((file) => new Request(file, { cache: 'reload' }))),
    ),
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches
      .keys()
      .then((copies) =>
        Promise.all(
          copies
            .filter((copy) => copy.startsWith(name) && copy !== name + self.version)
            .map((copy) => caches.delete(copy)),
        ),
      )
      .then(() => self.clients.claim()),
  );
});

self.addEventListener('fetch', (event) => {
  event.respondWith(
    caches
      .match(event.request, { ignoreSearch: true, ignoreVary: true })
      .then((copy) => copy ?? fetch(event.request)),
  );
});
