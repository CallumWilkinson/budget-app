/**
 * Frontend dependency rules. Frozen with the other quality gates after Milestone 0.
 * @type {import('dependency-cruiser').IConfiguration}
 */
module.exports = {
  forbidden: [
    {
      name: 'no-circular',
      severity: 'error',
      comment:
        'Circular imports make modules impossible to reason about in isolation.',
      from: {},
      to: { circular: true },
    },
    {
      name: 'no-orphans',
      severity: 'error',
      comment: 'Every source file must be used. Delete it instead.',
      from: {
        orphan: true,
        pathNot: [
          '\\.d\\.ts$',
          '(^|/)[^/]+\\.config\\.(js|cjs|mjs|ts)$',
          '^src/test-setup\\.ts$',
        ],
      },
      to: {},
    },
    {
      name: 'api-layer-has-no-ui',
      severity: 'error',
      comment:
        'API client code talks to the server only; it must not import React or components.',
      from: { path: '^src/api' },
      to: { path: ['\\.tsx$', '^node_modules/react'] },
    },
    {
      name: 'no-test-code-in-production',
      severity: 'error',
      comment: 'Production code must never import test files or test helpers.',
      from: { pathNot: '\\.(test|spec)\\.tsx?$|^src/test-setup\\.ts$|^e2e/' },
      to: { path: '\\.(test|spec)\\.tsx?$|^src/test-setup\\.ts$|^e2e/' },
    },
    {
      name: 'no-dev-dependencies-in-production-code',
      severity: 'error',
      comment: 'Code shipped to users may only use runtime dependencies.',
      from: {
        path: '^src/',
        pathNot: '\\.(test|spec)\\.tsx?$|^src/test-setup\\.ts$',
      },
      to: { dependencyTypes: ['npm-dev'] },
    },
    {
      name: 'not-to-unresolvable',
      severity: 'error',
      from: {},
      to: { couldNotResolve: true },
    },
  ],
  options: {
    doNotFollow: { path: 'node_modules' },
    tsPreCompilationDeps: true,
    tsConfig: { fileName: 'tsconfig.app.json' },
    enhancedResolveOptions: {
      exportsFields: ['exports'],
      conditionNames: ['import', 'require', 'node', 'default', 'types'],
    },
  },
};
