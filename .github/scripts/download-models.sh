#!/usr/bin/env bash
set -euo pipefail
mkdir -p UnityProject/Assets/StreamingAssets/Models/{vehicles,props,infrastructure,characters,buildings,nature}
# CC0 realistic models with embedded PBR textures and published mesh statistics.
# Houses: Mint European House (19,158 tris, 3 textures), Village House (19,150 tris, 3 textures).
curl -fL --retry 3 'https://cdn.mint.gg/owned-artifacts/121e04cc10a3af89be9a8b5979a6b0525370c478e834a7438da645814d498f73' -o UnityProject/Assets/StreamingAssets/Models/buildings/House1.glb
curl -fL --retry 3 'https://cdn.mint.gg/owned-artifacts/2c1f3290ad886f3c770563e15e331c4933abebfd7a50eca9a240745f8343e4a9' -o UnityProject/Assets/StreamingAssets/Models/buildings/House2.glb
# Mature Scots pine and European rowan, both CC0 with LODs and wind metadata.
curl -fL --retry 3 'https://tevy.dev/models/scots-pine/v1/lod0.glb' -o UnityProject/Assets/StreamingAssets/Models/nature/PineTree.glb
curl -fL --retry 3 'https://tevy.dev/models/rowan/v1/lod0.glb' -o UnityProject/Assets/StreamingAssets/Models/nature/Tree_Autumn.glb
# Keep the existing detailed worker and streetlight until dedicated replacements are validated.
cp UnityProject/Assets/FiberEmpire/Art/Models/characters/Worker.glb UnityProject/Assets/StreamingAssets/Models/characters/Worker.glb
cp UnityProject/Assets/FiberEmpire/Art/Models/props/Streetlight.glb UnityProject/Assets/StreamingAssets/Models/props/Streetlight.glb
curl -fL --retry 3 'https://cdn.mint.gg/owned-artifacts/8b75dc4e6ebf3e7ace1ef0e9080c6bdcde95acda4de5c10605bcc14c10809d8c' -o UnityProject/Assets/StreamingAssets/Models/vehicles/ServiceTruck.glb
for f in UnityProject/Assets/StreamingAssets/Models/{vehicles/ServiceTruck,props/Streetlight,characters/Worker,buildings/House1,buildings/House2,nature/PineTree,nature/Tree_Autumn}.glb; do
  test -s "$f"
  test "$(head -c 4 "$f")" = "glTF"
done
ls -lh UnityProject/Assets/StreamingAssets/Models/{vehicles/ServiceTruck,props/Streetlight,characters/Worker,buildings/House1,buildings/House2,nature/PineTree,nature/Tree_Autumn}.glb
