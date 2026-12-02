import { createRequire } from 'node:module'
import { dirname, join } from 'node:path'

import { defineConfig } from '@hey-api/openapi-ts'

// oxfmt runs through node and its own entry point, not the node_modules/.bin shim: cross-spawn 7.1.0 (the fix for
// GHSA-ghv9-86vm-4v8m) no longer starts the Windows .cmd shim correctly, and the shim then looks in the wrong folder.
const oxfmtPackage = createRequire(import.meta.url).resolve('oxfmt/package.json')
const oxfmtBin = join(dirname(oxfmtPackage), 'bin', 'oxfmt')

// The contract is committed by the backend (api/BccCode.Template.Api/BccCode.Template.Api.json, written by `pnpm generate`). CI regenerates the client and fails on a diff.
export default defineConfig({
  input: '../api/BccCode.Template.Api/BccCode.Template.Api.json',
  output: {
    path: './src/client',
    postProcess: [
      {
        command: process.execPath,
        args: [oxfmtBin, '{{path}}'],
      },
    ],
  },
  plugins: [
    {
      name: '@hey-api/sdk',
      operations: {
        methodName: {
          casing: 'camelCase',
        },
        strategy: 'byTags',
        nesting(operation) {
          return [operation.operationId ?? operation.id]
        },
        containerName: (n) => n + 'Client',
      },
    },
    {
      name: '@hey-api/client-fetch',
      baseUrl: '',
      throwOnError: true,
      runtimeConfigPath: './src/api.ts',
    },
    {
      name: '@hey-api/typescript',
      enums: {
        case: 'PascalCase',
        enabled: true,
        mode: 'javascript',
      },
    },
  ],
})
