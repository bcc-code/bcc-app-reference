import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createApp, h, type App } from 'vue'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import { apiFetch } from '@/api'
import type { ListBusinessProcessesResponse } from '@/client'
import { client } from '@/client/client.gen'
import { installBccComponentLibrary } from '@/csp'
import { createTemplateI18n } from '@/i18n'
import BusinessProcessPage from './BusinessProcessPage.vue'

// jsdom has no ResizeObserver, which the diagram uses to grow its rows to the tallest box.
vi.stubGlobal(
  'ResizeObserver',
  class {
    observe() {}
    disconnect() {}
  },
)

const step = { trigger: null, actor: null, screen: null, code: null, publishes: [], rules: [], examples: [] }
const archive: ListBusinessProcessesResponse = {
  businessProcesses: [
    {
      id: 'archive-a-note',
      name: 'Archive a note',
      owner: 'Not named yet',
      version: 'a3111de7',
      steps: [
        {
          ...step,
          name: 'ArchiveNoteRequest',
          module: 'Notes',
          trigger: 'The owner archives a note',
          actor: "The note's owner",
          code: 'Notes/ArchiveNote',
          publishes: ['NoteArchivedMessage'],
          rules: [
            {
              text: 'An archived note is gone for everyone',
              examples: [
                { name: 'A second archive finds nothing', steps: ['Given an archived note', 'Then there is no such note'] },
              ],
            },
          ],
        },
        { ...step, name: 'NoteArchivedMessage', module: 'Notes' },
      ],
      links: [{ from: 'ArchiveNoteRequest', to: 'NoteArchivedMessage', via: 'NoteArchivedMessage' }],
    },
  ],
}

let app: App | undefined

async function render(id: string): Promise<HTMLElement> {
  client.setConfig({ baseUrl: 'http://localhost', throwOnError: true, fetch: () => Promise.resolve(Response.json(archive)) })
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/:path(.*)*', component: { render: () => null } }],
  })
  const element = document.createElement('div')
  app = createApp({ render: () => h(BusinessProcessPage, { id }) })
  installBccComponentLibrary(app, undefined)
  app.use(createTemplateI18n('en')).use(router).use(VueQueryPlugin, { queryClient: new QueryClient() })
  app.mount(element)
  await vi.waitFor(() => expect(element.querySelector('[role=status]')).toBeNull())
  return element
}

const text = (element: Element) => element.textContent?.replaceAll(/\s+/g, ' ').trim()

describe('BusinessProcessPage', () => {
  afterEach(() => {
    app?.unmount()
    client.setConfig({ fetch: apiFetch })
  })

  it('shows each step with its role, its rules with their examples, and what it sends', async () => {
    const page = await render('archive-a-note')

    expect(page.querySelector('h1')?.textContent).toBe('Archive a note')
    expect(page.querySelectorAll('[data-testid=diagram] [data-testid=step]')).toHaveLength(2)
    const cells = [...page.querySelectorAll('[data-testid=steps] tbody tr')].map((row) =>
      [...row.querySelectorAll('th, td')].map(text),
    )
    expect(cells[0]?.slice(0, 2)).toEqual(['The owner archives a note', "The note's owner"])
    // The steps of an example are lines of their own (display: block), with nothing between them in the text.
    for (const part of [
      'An archived note is gone for everyone',
      'A second archive finds nothing',
      'Given an archived note',
      'Then there is no such note',
    ])
      expect(cells[0]?.[2]).toContain(part)
    expect(cells[0]?.[3]).toContain('Sends NoteArchivedMessage')
    expect(cells[1]?.slice(0, 2)).toEqual(['Note archived message', 'The system'])
  })

  it('says so for a business process that does not exist', async () => {
    const page = await render('no-such-process')

    expect(page.textContent).toContain('There is no such business process.')
  })
})
