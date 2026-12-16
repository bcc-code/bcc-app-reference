import type { BusinessProcessItem } from '@/client'

/** A name in code as words: EventRescheduling is "Event rescheduling". */
export const words = (name: string) => name.replaceAll(/(?<!^)([A-Z])/g, ' $1').replace(/(?<= )[A-Z]/g, (c) => c.toLowerCase())

/**
 * Where each step of a business process is drawn, on a grid: a lane per module whose code takes a step, in the order of
 * their steps; the steps in columns across. A step's column is the longest way to it along the links, so
 * every arrow goes right. Steps of one lane in one column get a row each, in the order they come.
 */
export function place({ steps, links }: Pick<BusinessProcessItem, 'steps' | 'links'>) {
  const column = new Map(steps.map((step) => [step.name, 0]))
  // A round per step is enough for the longest way, and a loop in the links cannot keep it going.
  for (let round = 0; round < steps.length; round++)
    for (const link of links) column.set(link.to, Math.max(column.get(link.to) ?? 0, (column.get(link.from) ?? 0) + 1))

  const taken = new Map<string, number>()
  const placed = steps.map((step) => {
    const lane = step.module
    const cell = `${lane} ${column.get(step.name)}`
    const row = taken.get(cell) ?? 0
    taken.set(cell, row + 1)
    return { ...step, lane, column: column.get(step.name)!, row }
  })
  const names = [...new Set(placed.map((step) => step.lane))]
  let top = 0
  const lanes = names.map((name) => {
    const rows = Math.max(1, ...placed.filter((step) => step.lane === name).map((step) => step.row + 1))
    top += rows
    return { name, top: top - rows, rows }
  })
  return { lanes, steps: placed, rows: top, columns: Math.max(0, ...placed.map((step) => step.column)) + 1 }
}
