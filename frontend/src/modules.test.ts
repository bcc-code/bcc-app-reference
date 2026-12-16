// @vitest-environment node
import { existsSync, readdirSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

// What a backend module's files are in, directly or in an area of it: not areas, so not mirrored here.
const kinds = ['Commands', 'Queries', 'Handlers', 'Models']

function folders(dir: string): string[] {
  return readdirSync(dir, { withFileTypes: true })
    .filter((entry) => entry.isDirectory() && !kinds.includes(entry.name) && entry.name !== 'bin' && entry.name !== 'obj')
    .map((entry) => entry.name.charAt(0).toLowerCase() + entry.name.slice(1))
}

// Every folder of a domain project is a module (ADR 0033).
const api = join(import.meta.dirname, '..', '..', 'api')
const projects = ['BccCode.Template.Domain.Core', 'BccCode.Template.Domain.Features'].map((project) => join(api, project))
const frontend = join(import.meta.dirname, 'modules')
const backendModules = projects.flatMap((project) => folders(project))

function backendFolders(module: string): string[] {
  const name = module.charAt(0).toUpperCase() + module.slice(1)
  return projects.filter((project) => existsSync(join(project, name))).flatMap((project) => folders(join(project, name)))
}

// A module, and a folder in it, has one name on both sides, camelCased here (ADR 0033). A backend folder needs no folder here
// until it has a page.
describe('modules', () => {
  it('each has a backend module of the same name', () => {
    expect(backendModules).toContain('access')
    expect(folders(frontend).filter((name) => !backendModules.includes(name))).toEqual([])
  })

  it('each folder in a module has a backend folder of the same name in it', () => {
    expect(backendFolders('access')).toContain('people')
    expect(
      folders(frontend).flatMap((module) =>
        folders(join(frontend, module))
          .filter((name) => !backendFolders(module).includes(name))
          .map((name) => `${module}/${name}`),
      ),
    ).toEqual([])
  })
})
