import { describe, expect, it } from 'vitest'
import { place, words } from './chart'

const step = (name: string, module: string) => ({
  name,
  module,
  trigger: null,
  actor: null,
  screen: null,
  code: null,
  publishes: [],
  rules: [],
  examples: [],
})

describe('place', () => {
  it('puts each step after the steps that lead to it, a lane per module in the order of their steps, and two of a lane in one column on rows of their own', () => {
    const {
      lanes,
      steps,
      rows: total,
      columns,
    } = place({
      steps: [step('reschedule', 'Events'), step('check', 'Planning'), step('notify', 'Planning'), step('approve', 'Events')],
      links: [
        { from: 'reschedule', to: 'check', via: 'EventRescheduling' },
        { from: 'reschedule', to: 'notify', via: 'EventRescheduled' },
      ],
    })

    expect(steps.map(({ name, lane, column, row }) => [name, lane, column, row])).toEqual([
      ['reschedule', 'Events', 0, 0],
      ['check', 'Planning', 1, 0],
      ['notify', 'Planning', 1, 1],
      ['approve', 'Events', 0, 1],
    ])
    expect(lanes.map(({ name, top, rows }) => [name, top, rows])).toEqual([
      ['Events', 0, 2],
      ['Planning', 2, 2],
    ])
    expect([total, columns]).toEqual([4, 2])
  })

  it('stops on a loop in the links', () => {
    const { steps } = place({
      steps: [step('a', 'Events'), step('b', 'Events')],
      links: [
        { from: 'a', to: 'b', via: 'A' },
        { from: 'b', to: 'a', via: 'B' },
      ],
    })

    expect(steps).toHaveLength(2)
  })
})

describe('words', () => {
  it('writes a name in code as words', () => {
    expect([words('EventRescheduling'), words('RescheduleEventRequest'), words('Shift')]).toEqual([
      'Event rescheduling',
      'Reschedule event request',
      'Shift',
    ])
  })
})
