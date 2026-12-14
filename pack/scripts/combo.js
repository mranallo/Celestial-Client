export class Combos {
  entries = new Map()
  hit(id, target, tick) {
    const prev = this.entries.get(id)
    const count = prev?.target === target && tick - prev.tick < 60 ? prev.count + 1 : 1
    this.entries.set(id, {target, tick, count})
    return count
  }
  clear(id) { return this.entries.delete(id) }
}
