# Epic: Pizza Rush 3D

**Goal**: One player races a pizza truck down a 3D road full of hazards while the other cooks in the back, and every pothole, swerve and slammed brake sends dough, toppings and the cook flying. (Brief pitch)
**Source**: `design/game-brief.md` (workflow: minimal — no GDDs, no ADRs)
**Engine**: Unity 6000.7.0f1 · code root `PizzaCoop/Assets`
**Reference build**: `prototypes/pizza-rush-2/` (browser one-shot: how it plays, and its tuning values in `config.js`)

## Scope (first slice)

The two core loops and their link, per the brief's Build order step 1: driving with
obstacles, cooking in the truck, the kitchen physically riding the truck, two players
on one screen, and the win/lose at the finish. Feature 7 (Slapstick feedback) is left
for a later slice; features 6 and 8 are marked built in the prototype.

## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | Truck driving handling | Logic | Complete | N/A (minimal) |
| 002 | The route and its obstacles | Integration | Complete | N/A (minimal) |
| 003 | Cooking in the truck kitchen | Logic | Complete | N/A (minimal) |
| 004 | Two players, split screen | Integration | Complete | N/A (minimal) |
| 005 | The kitchen rides the truck + win/lose | Integration | Complete | N/A (minimal) |
| 006 | Crash chaos | Logic + Visual/Feel | Complete | N/A (minimal) |
| 007 | The city and free driving | Integration + Visual/Feel | Complete | N/A (minimal) |
| 008 | The destination marker, deliveries and the timer | Integration + UI + Visual/Feel | Complete | N/A (minimal) |
| 009 | Nervous handling | Logic + Visual/Feel | Complete | N/A (minimal) |
| 010 | Real models for the truck and the street lamp | Visual/Feel | Complete | N/A (minimal) |
| 011 | Blender models and variations for the placeholder props | Visual/Feel | Complete | N/A (minimal) |
| 012 | A customer waits at each delivery stop | Integration + Visual/Feel | Complete | N/A (minimal) |
| 013 | The cook gets a funny 3D character of their own | Visual/Feel | Complete | N/A (minimal) |
| 014 | Audio polish: better files, fewer useless sounds, a proper mix | Visual/Feel | Ready | N/A (minimal) |
| 015 | Online co-op, first slice: host, join by code, one run over Unity Relay | Integration | Ready | N/A (minimal) |
| 016 | Steam friends on the main menu: invite a friend into your party | Integration + UI | Blocked (needs 015) | N/A (minimal) |
| 017 | Brainstorm: how the game grows into a complete game | Design | Ready | N/A (minimal) |
| 018 | Timed shift, customers who wait, stars by points | Logic + Integration + UI | Complete | N/A (minimal) |
| 019 | Level data, city select and saved stars | Logic + Integration + UI | Complete | N/A (minimal) |
| 020 | Multi-step recipes and swappable machines | Logic + Integration | Complete | N/A (minimal) |
| 021 | New York kitchen: the pizza burger | Logic + Visual/Feel | Draft | N/A (minimal) |
| 022 | New York look and roads | Visual/Feel + Integration | Draft | N/A (minimal) |
| 023 | Tokyo kitchen: the pizza maki | Logic + Visual/Feel | Draft | N/A (minimal) |
| 024 | Tokyo look and rain | Visual/Feel + Integration | Draft | N/A (minimal) |
| 025 | Valencia kitchen: the pizza paella | Logic + Visual/Feel | Draft | N/A (minimal) |
| 026 | Valencia look and fireworks | Visual/Feel + Integration | Draft | N/A (minimal) |
| 027 | Sliding equipment | Logic + Visual/Feel | Draft | N/A (minimal) |
| 028 | Blackout with the cook's map | Integration + UI + Visual/Feel | Draft | N/A (minimal) |
| 029 | Limited stock and restocking | Logic + Integration + UI | Draft | N/A (minimal) |
| 030 | Dark kitchen and charging stations | Integration + Visual/Feel | Draft | N/A (minimal) |
| 031 | Chef and truck skins | UI + Visual/Feel | Draft | N/A (minimal) |
| 032 | Difficulty and star balancing | Design + Config/Data | Draft | N/A (minimal) |
| 033 | What gets knocked loose, and lost food out of the back window | Visual/Feel + Integration | Complete | N/A (minimal) |
| 034 | Keep the truck moving (hot pizzas, rival gang) | Logic + Integration + Visual/Feel | Complete | N/A (minimal) |
| 035 | The cook throws things at chasers | Logic + Integration + Visual/Feel | Draft | N/A (minimal) |
| 036 | Police | Logic + Integration + Visual/Feel | Draft | N/A (minimal) |
| 037 | Save slots | Logic + Integration + UI | Complete | N/A (minimal) |

**Ready** can be built as written. **Draft** records the idea: its open questions are answered with the person first. Build order and sizes: `design/expansion/expansion-directions.md`.
