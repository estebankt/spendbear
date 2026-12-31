/* Sends the app's calls to Auth0 to the stand-in. */
const original = globalThis.fetch;
globalThis.fetch = (input, init) => {
  const url = typeof input === 'string' ? input : (input.url ?? String(input));
  if (!url.includes('//auth.example.test')) return original(input, init);
  return original(url.replace('//auth.example.test', '//localhost:9443'), init ?? (input instanceof Request ? input : undefined));
};
