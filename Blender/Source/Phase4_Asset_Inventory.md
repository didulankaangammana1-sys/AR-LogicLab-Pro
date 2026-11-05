# Phase 4 Asset Inventory

## Scope and conventions

This inventory covers the Phase 4 logic models and Unity-ready assets only. Keep the existing `AND_Gate_Working_Original.blend` and `LogicGates_Premium.blend` sources intact. The new circuit hardware will use a separate editable Blender source file so its generation and exports do not rewrite the gate project.

Use Blender units as meters. The gate face is modeled in the XY plane with its front along +Z; FBX export uses Unity-compatible Y-up and -Z-forward axes at scale 1.0. Keep geometry static, low-poly, and untextured; Unity URP Lit materials provide the shared navy titanium, cyan signal, blue output, glyph, and recessed socket finish.

## Model inventory

| Model | Inputs | Outputs | Symbol or role | Unity asset |
| --- | ---: | ---: | --- | --- |
| AND | A, B | Y | D-shaped AND symbol | `Gate_AND` prefab |
| OR | A, B | Y | Curved OR symbol | `Gate_OR` prefab |
| NOT | A | Y | Triangle with output inversion bubble | `Gate_NOT` prefab |
| NAND | A, B | Y | AND symbol with output inversion bubble | `Gate_NAND` prefab |
| NOR | A, B | Y | OR symbol with output inversion bubble | `Gate_NOR` prefab |
| XOR | A, B | Y | OR symbol with distinct extra input arc | `Gate_XOR` prefab |
| XNOR | A, B | Y | XOR symbol with output inversion bubble | `Gate_XNOR` prefab |
| Circuit board | 12 socket anchors | — | Navy board with cyan perimeter, circuit traces, and keyed terminal sockets | `CircuitBoard` prefab |
| Input switch | — | `PORT_OUT_A` | Toggle switch with status ring | `InputSwitch` prefab |
| Output LED | `PORT_IN_LED` | — | Emissive cyan lens and machined bezel | `OutputLED` prefab |
| Connection socket | `PORT_IN`, `PORT_OUT` | pass-through | Recessed, keyed connector | `ConnectionSocket` prefab |
| Half adder | `PORT_IN_A`, `PORT_IN_B` | `PORT_OUT_SUM`, `PORT_OUT_CARRY` | Distinct XOR sum path and AND carry path | `HalfAdder` prefab |

## Validation budgets

- Existing logic gates: Blender source meshes contain 1,400–3,492 triangles; round-tripped FBX imports contain 3,260–9,364 triangles after modifier evaluation. Keep each gate below 10,000 imported triangles and preserve exact connector counts. Both counts are recorded in `LogicGates_Manifest.json`.
- Circuit board and half adder: target fewer than 8,000 and 5,000 triangles, respectively.
- Input switch, output LED, and connection socket: target fewer than 2,000 triangles each.
- Every reusable Unity prefab must have a visible mesh, a body collider, and named connector transforms; each signal connector also receives a trigger collider.
- Phase 4 preview assets stay outside Unity build scenes unless a later phase explicitly requests runtime placement.

## Completion notes

The seven gate models, their FBX exports, the original AND source, the premium gate source, shared URP materials, and gate prefabs were already present in the starting repository and are audited in place. The board and additional component models and prefabs are the remaining planned Phase 4 assets.
