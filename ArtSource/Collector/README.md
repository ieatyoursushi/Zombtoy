# The Collector

Open [Collector.blend](Collector.blend) in Blender 5.2.3. The three collections contain separate, editable parts with a shared palette and presentation rig. [Lineup.png](Lineup.png) shows the camera view. These are concept models only.

| From left | First phase | After the shell breaks |
| --- | --- | --- |
| Lost & Found | A humanoid made of plush toys, alphabet blocks and train wheels. Its long arm sweeps an arc while the short bear hand guards its chest. | Shoot the wheel joints to break the outer frame. The smaller chest rabbit takes over and springs between discarded limbs. |
| Prize Widow | A walking carnival cage. The claws rake marked lanes and gather loose toys. | Break two legs to open the gate. The key unwinds and drops the prizes in short waves, exposing the lock between waves. |
| The Toy Trawler | A wind-up toy chest on tracks. Its two puppets point down the lane before a charge. | Crack the cyclops lock to split off the puppets. The open chest only bites straight ahead, leaving a flank attack window. |

To regenerate the models and render from the repository root, run the command below. It replaces both generated files, so save hand edits under another name.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background -t 7 --factory-startup --python-exit-code 1 -P ArtSource/Collector/create.py
```
