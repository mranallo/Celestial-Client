import assert from "node:assert/strict"
import { Combos } from "../pack/scripts/combo.js"
const c = new Combos()
assert.equal(c.hit("a","b",0),1)
assert.equal(c.hit("a","b",59),2)
assert.equal(c.hit("a","b",119),1)
assert.equal(c.hit("a","c",120),1)
c.clear("a")
assert.equal(c.hit("a","c",121),1)
