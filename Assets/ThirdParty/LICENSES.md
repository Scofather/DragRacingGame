# Third-party assets

Every asset in `Assets/ThirdParty/` must have a licence that allows use in a game that is sold or
earns money from ads and purchases. Record each one here before committing it.

| Asset | Source (store page) | Licence | Bought / downloaded | Used for |
|-------|---------------------|---------|---------------------|----------|
| Rally hatchback (`Resources/Cars/street_coupe.fbx`) | Original model made for this game in Blender | Own work | 2026-12-31 | Street Coupe, Vortex GT-4 |

## Car models

The game loads car models from `Assets/ThirdParty/Resources/Cars/<car id>.prefab`. The car IDs are
`street_coupe`, `kestrel_r`, `ironclad_gt`, `halcyon_x`, `vortex_gt4`, `kurogane_kx`, `monarch_rs8`,
`nordic_680` and `aether_v12` (see `Assets/Scripts/Career/CatalogDefault.cs`).
Rivals drive their tier's original car, except Viper Jax, Rook Sterling and Astrid Vance, who drive
Apex cars. A prefab should face +Z (forward) with its origin on the ground
between the wheels; `CarVisual` scales it to 4.5 m long. With no prefab for a car, the game keeps the
built-in primitive shapes.

Pick models that don't copy a real manufacturer's design or badges: the cars' names are original
and the models should be too.
