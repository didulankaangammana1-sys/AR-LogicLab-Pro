# Phase 4 Asset Validation

Date: 2026-11-05; Tools: Blender 5.2.2 LTS; Unity 6000.6.8f1

## Blender and FBX checks

All seven existing gate FBXs and all five component FBXs were imported back into Blender 5.2.2. Port anchors, mesh bounds, and mobile triangle limits were checked. Gate input/output counts and inversion bubbles match the asset inventory. The existing editable gate source and the original AND source remain intact.

### Gate exports

The existing `triangles` and `meshObjects` fields record source Blender meshes before export modifiers. The `fbxTriangles` and `fbxMeshObjects` fields record actual imported FBX geometry.

| Gate | Inputs | Outputs | Inversion bubble | FBX triangles |
| --- | ---: | ---: | --- | ---: |
| AND | 2 | 1 | No | 5,200 |
| OR | 2 | 1 | No | 8,452 |
| NOT | 1 | 1 | Yes | 3,260 |
| NAND | 2 | 1 | Yes | 5,672 |
| NOR | 2 | 1 | Yes | 8,924 |
| XOR | 2 | 1 | No | 8,892 |
| XNOR | 2 | 1 | Yes | 9,364 |

### Added components

| Asset | Imported FBX meshes | Triangles | Named anchors |
| --- | ---: | ---: | --- |
| CircuitBoard | 72 | 5,596 | 12 sockets |
| InputSwitch | 10 | 1,100 | `PORT_OUT_A` |
| OutputLED | 8 | 1,104 | `PORT_IN_LED` |
| ConnectionSocket | 12 | 896 | `PORT_IN`, `PORT_OUT` |
| HalfAdder | 32 | 3,372 | A, B, SUM, CARRY |

Each component FBX is meter-scaled, with Blender-to-Unity Y-up / -Z-forward export settings. Blender round-trip bounds were between 0.16 m and 2.78 m across the component family.

## Unity checks

The Unity editor compiled the updated `LogicGateAssetBuilder.cs`; the editor assembly was refreshed and no C# compiler errors were recorded. The first Phase 4 builder run imported the five component models and wrote the five named prefabs before it stopped while creating the preview scene.

Prefab YAML checks found one body `BoxCollider` on every component, with trigger `SphereCollider` counts matching each anchor: CircuitBoard 12, InputSwitch 1, OutputLED 1, ConnectionSocket 2, and HalfAdder 4. The five new prefabs have no missing-script references, and all their internal GUID references resolve to assets in the Unity project. Existing gate prefabs each have one body collider, the expected two or three port colliders, and no missing-script references.

The five Unity FBX `.meta` files use `globalScale: 1`, disable readable mesh copies, and preserve model hierarchy. The component prefab builder maps renderers to the existing URP/Lit materials and validates them before writing each prefab.

## Pending Unity verification

The first Unity run stopped at `Could not activate the Phase 4 preview scene while building it.` The builder was then changed to place preview objects directly into the additive scene, and Unity compiled that change, but the menu action could not be run again: the Windows app-control bridge repeatedly returned `failed to activate captured window` after reselecting the Unity window.

As a result, `Assets/_Project/Scenes/06_Phase4AssetPreview.unity` was not created or opened for visual review. The corrected CircuitBoard FBX was copied into Unity after its earlier import; the last captured Editor.log predates that copy, so its Unity reimport is not confirmed. Older Editor.log entries still include warnings from the previous trace mesh and the first preview attempt. Re-run **Tools > AR LogicLab > Build Phase 4 Component Prefabs and Preview** in the Unity editor to import the updated board and confirm the saved scene.

No Android build or physical phone test was performed.
