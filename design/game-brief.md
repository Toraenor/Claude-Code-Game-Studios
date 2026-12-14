# Game Brief: Pizza Rush 3D

## In your words
I want to create an asymetrical coop game : 1 player drives a pizza truck and has to dodge obstacles on his way during a whole level, and 1 other player is inside the pizza truck while the first player is driving and has to make pizza recipes. The games needs to be heavily focused on physics so that the road that the first player will drive will cause trouble to the player inside the truck  doing the recipes if he doesnt drive properly
1. Players: it absolutely needs to have to players, should be able to be played online or on one screen with split screen with two controller or one with keyboard/mouse and one with controller
2. Driver's view: like a racing game, it needs to be a 3D game btw
4. Feel: slapstick chaos
5. Look: cartoon, maybe in the same style as overcooked and/or cuphead
6. Challenge: the player that cooks needs to have done all his recipes in the time needed, or maybe before the first player finishes the "race" with the pizza truck
7. Goal: right now lets go for all recipes are served at the end
8. Slice

**Pitch:** One player races a pizza truck down a 3D road full of hazards while the other cooks in the back, and every pothole, swerve and slammed brake sends dough, toppings and the cook flying.

**Genre:** asymmetric co-op + racing

**Leads:** co-op leads the roles, orders and end screen; racing leads the truck's handling and the road; the kitchen's physics is driven by the truck.

**Controls:** Each player joins with a device: a gamepad or the keyboard (and mouse). Driver: left stick or A/D (arrows when sharing a keyboard) steer, right trigger or W accelerate, left trigger or S brake, Y / R reset onto the road, B / H horn. Cook: left stick or WASD move, A / E pick up, place, use, X / Q shout. *(guessed)*

**Question:** Does bad driving make the cook's job chaotic in a funny way, and does it push the two players to shout at each other?

**Hooks:** The kitchen is a physics box riding on the truck: braking, steering, bumps, jumps and crashes really throw the cook, ingredients and pizzas around.

**Intent:** needs 2 players (you said)

**Online:** session: needs a server, so not built; built instead: two players on one screen, split screen.

## Look and references
- Mood: slapstick 1930s cartoon meets a busy cartoon kitchen; bouncy, warm and loud.
- Camera and scale: 3D, side-by-side split screen. Driver: chase camera behind the truck, racing style. Cook: tilted camera into the truck's box with the roof cut away, fixed to the truck, the road swinging past through the open sides and back. *(provisional)*
- Shapes: round, chunky and squashy; rubber-hose cook, fat-wheeled truck, oversized ingredients; hazards blocky and sharp-edged.
- Palette: warm cream and tomato red (truck, kitchen), dusty greens and ochre (countryside), hazard orange and black (threats); shadows cooler, toward blue-violet.
- Rules: 3-band toon shading, thick black ink outlines on every object, flat colour with a few painted details.
- Signature: an old-cartoon film look over both screens (grain, soft vignette, a slight frame wobble), and squash and stretch on everything that lands.
- References: Overcooked (chunky busy-kitchen props, slapstick readability), Cuphead (1930s rubber-hose cartoon, ink lines, film grain): their mood only, never their characters, art or interface. Every figure drawn as a 3D model, no emoji, no plain shapes.

## First minute
Both players join on the title screen by pressing a button on their device and pick Driver or Cook. The truck waits at the start line; the order board shows 6 pizzas to bake before the finish. The driver accelerates onto a gentle country road; the cook grabs dough, slaps it on the counter, adds sauce and cheese and slides it into the oven. Around 20 seconds in, the first pothole bounces the pizza off the counter: the cook yells, the driver laughs, and the road gets worse.

## Challenge
Potholes, slow cars and cone lines arrive within 20 seconds; speed bumps, oil slicks and tighter bends by the middle; ramps and jumps in the last third. Crashes and bumps send things flying, and a pizza on the floor is ruined. A finished pizza must reach the delivery rack, which can spill too. There is a deadline at the finish, so the driver cannot just crawl.

## Core loop
- The driver races the road and dodges hazards, trading speed (the deadline) against smoothness (the kitchen).
- The cook builds pizzas from the orders: dough, toppings, oven, boxed in the delivery rack, while the floor moves.
- They honk and shout warnings; each finished order is ticked off the board.
- At each destination: slow down in the zone to hand over a boxed pizza from the rack and get time for the next trip; all 6 delivered before the timer ends is a win, otherwise a fail, and they retry.

## Goal & fail state
- Win: make all 6 deliveries before the timer runs out. The first destination sets the starting time and each delivery adds the time for the next trip (about 14 m/s plus a margin). A delivery is made by entering the active destination's zone slowly (under 8 m/s) while a boxed pizza stands in the rack, and takes that pizza.
- Lose: the timer reaches 0 first. Stars for time left and pizzas not wasted.

## Features
- [x] Two players, split screen, each on a gamepad or the keyboard (and mouse), with a join screen
- [x] 3D truck with arcade racing handling: accelerate, brake to turn, slide, reset onto the road
- [x] A kitchen that rides the truck: real inertia from braking, steering, bumps, jumps and crashes on the cook, ingredients and pizzas
- [x] One 3D city to free-drive: potholes, speed bumps, traffic, cones, oil, ramps; six delivery destinations shown by a beacon and a HUD arrow, each with a deadline
- [x] Cooking: dough, sauce, cheese, pepperoni, mushrooms; counter, oven that cooks and burns, trash, delivery rack; 6 orders across 4 recipes
- [x] Team signals: horn warning for the cook, shout for the driver, an order board both see
- [ ] Slapstick feedback: squash and stretch, the cook stumbling, splats, screen shake, sound effects and engine pitch
- [x] End screen with each player's part (pizzas made, crashes avoided) and stars

## Keep
-

## Avoid
- Overcooked's and Cuphead's names, art, characters and interface

## Out of scope
- Online co-op with a friend on another machine → needs a server: not built yet
- New shared tools chapter by chapter → grow it
- A career of routes or cups → grow it
- Truck upgrades and tuning → add it as a feature

## Build order
1. One route from start to finish with both roles, the physics link between the truck and the kitchen, the win when every order is boxed by the finish, and the losses (orders missing at the finish, or the deadline).
