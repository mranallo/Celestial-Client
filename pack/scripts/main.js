import { world, system, EntityDamageCause } from "@minecraft/server"
import { Combos } from "./combo.js"

const combos = new Combos()
world.afterEvents.entityHurt.subscribe(({hurtEntity, damageSource, damage}) => {
  if (damage <= 0) return
  if (combos.clear(hurtEntity.id) && hurtEntity.typeId === "minecraft:player")
    hurtEntity.onScreenDisplay.setActionBar(" ")
  const attacker = damageSource.damagingEntity
  if (damageSource.cause !== EntityDamageCause.entityAttack ||
      attacker?.typeId !== "minecraft:player" || hurtEntity.typeId !== "minecraft:player") return
  const count = combos.hit(attacker.id, hurtEntity.id, system.currentTick)
  attacker.onScreenDisplay.setActionBar("§9✦ §fCOMBO §b×" + count)
})
world.afterEvents.playerLeave.subscribe(e => combos.clear(e.playerId))
system.runInterval(() => {
  for (const player of world.getAllPlayers()) {
    const entry = combos.entries.get(player.id)
    if (entry && system.currentTick - entry.tick >= 60) {
      combos.clear(player.id)
      player.onScreenDisplay.setActionBar(" ")
    }
  }
}, 5)
