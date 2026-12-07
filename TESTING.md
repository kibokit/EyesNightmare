# Nightmare 0.2.0 test checklist
- [ ] BuildOnly succeeds and leaves game unchanged.
- [ ] Installer succeeds; loader lists Nightmare by Kibokit.
- [ ] Original difficulty popup lists casual, normal, hard, nightmare.
- [ ] Select nightmare, start run; introduction says 54 bags.
- [ ] Two distinct monsters are present at original spawn points, both moving independently.
- [ ] Both can pursue and kill player; no double-death transition or duplicate active cameras.
- [ ] All 54 distinct sacks can be collected; each increments count by one.
- [ ] Exit cannot complete at 53, can complete at 54.
- [ ] Eye view returns to the player correctly and key/door still work.
- [ ] Both monsters stop when dying/winning, no duplicate objects after restart.
- [ ] Return to menu: nightmare remains selected. Switch to each original difficulty: one monster and original sack quota/speed.
- [ ] Disable mod, restart: nightmare is gone, original difficulty selection works.
- [ ] Rollback restores the prior files; only test in a disposable copy if other patches were applied later.

## Split eye regression tests
- [ ] In Nightmare, collect an eye and press Q: left and right show different monsters simultaneously, with no stretching or missing rooms.
- [ ] One charge is consumed, both views last the original three seconds, and normal player view returns fullscreen.
- [ ] Use eyes repeatedly; no additional cameras or listeners accumulate.
- [ ] Compare both views as monsters turn and move to different rooms/floors.
- [ ] Death or scene restart while eye is active removes the split view.
- [ ] Change resolution between uses; viewports remain correct.
- [ ] Casual, Normal and Hard retain the original one-camera eye view.
- [ ] No errors tagged [Nightmare] Split eye fallback in output_log.txt.
