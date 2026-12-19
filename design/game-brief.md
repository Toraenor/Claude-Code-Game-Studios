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
Both players join on the title screen by pressing a button on their device and pick Driver or Cook. The truck waits at the start line; the order board shows the 3 waiting customers' orders. The driver accelerates onto a gentle country road; the cook grabs dough, slaps it on the counter, adds sauce and cheese and slides it into the oven. Around 20 seconds in, the first pothole bounces the pizza off the counter: the cook yells, the driver laughs, and the road gets worse.

## Challenge
Potholes, slow cars and cone lines arrive within 20 seconds; speed bumps, oil slicks and tighter bends by the middle; ramps and jumps in the last third. Crashes and bumps send things flying, and a pizza on the floor is ruined. A finished pizza must reach the delivery rack, which can spill too. The shift has a fixed clock, so the driver cannot just crawl.

## Core loop
- The driver races the road and dodges hazards, trading speed (the clock) against smoothness (the kitchen).
- The cook builds pizzas from the orders: dough, toppings, oven, boxed in the delivery rack, while the floor moves.
- They honk and shout warnings; a delivered or lost order leaves the board and a new customer's order takes its place.
- Three customers wait at once, each at their own stop. The driver picks whom to serve next (the arrows of customers whose pizza is boxed are bright), slows down in their zone to hand it over, and heads for the next. The faster a customer is served, the more points; the points earn the stars, and they retry for a better score.

## Goal & fail state
- A run is a shift: a fixed clock of 5 minutes. Deliveries add no time. *(changed by story 018; the numbers are starting values to tune by playing)*
- Every order belongs to a customer waiting at a stop in the city. 3 customers wait at once, each with one pizza, a letter and a colour (A pink, B teal, C orange) on their beacon, their HUD arrow and their board row. At most 2 of the 3 want the same pizza. *(changed 2026-12-19)*
- A delivery is made by entering a customer's zone slowly (under 8 m/s) while a box of their pizza stands in the rack; it is taken from whichever slot it is in. With only other pizzas in the rack the customer waits ("NOT THEIR PIZZA!"). A delivery on the very last moment still counts.
- A customer waits 120 s. Then the order is lost: the customer walks off. A box made for them stays in the rack and serves the next customer who wants that pizza. Each delivery or loss brings a new customer at least 160 m from the truck.
- Points: a delivery earns `40 + 60 x (wait left / 120 s)`, rounded to 5: 100 at once, 70 after a minute, 40 at the last second. A lost order costs 30 points; the score never goes below 0, so a lost order can take a star back.
- Hot pizzas *(story 034)*: a box is hot for 20 s after boxing, then cools over 40 s; a delivery's points are multiplied by `1 - 0.5 x cold` (cold from 0 to 1), so a cold pizza earns half. The rack hands over the oldest box of the pizza first. The board writes COLD! once that box is more than half cold, and the points say "+50 COLD".
- Rival gang *(story 034, on in today's shift, a setting of each shift)*: from 10 s in, then every 25 to 35 s, a rival van sets off along the streets for the order with the least time left that will still be waiting when it gets there (never the fresh order a theft leaves behind), from about 260 m away at 8 m/s (about 32 s on the way). If it reaches them first, the order is stolen: lost exactly like an expired one (-30), with "ORDER STOLEN!". A truck parked (under 1.5 m/s) for 6 s outside every customer's zone draws a rammer from about 70 m that drives into it at 15 m/s; driving 20 m off makes it give up. Rival vans are traffic cars, painted purple, each with a HUD arrow that says RIVAL.
- Stars: 300, 450 and 600 points earn 1, 2 and 3 stars, set per level. Nothing else counts: crashes, drops and top speed are shown as statistics only.
- Win: at least 1 star when the clock reaches 0. Lose: none. Both end screens show the points, how many the next star needed, the deliveries and the lost orders.

## Features
- [x] Two players, split screen, each on a gamepad or the keyboard (and mouse), with a join screen
- [x] 3D truck with arcade racing handling: accelerate, brake to turn, slide, reset onto the road
- [x] A kitchen that rides the truck: real inertia from braking, steering, bumps, jumps and crashes on the cook, ingredients and pizzas
- [x] One 3D city to free-drive: potholes, speed bumps, traffic, cones, oil, ramps; three waiting customers at a time, each shown by a beacon and a HUD arrow in their colour, against a fixed clock
- [x] Cooking: dough, sauce, cheese, pepperoni, mushrooms; counter, oven that cooks and burns, trash, delivery rack; 3 orders open at a time (one per waiting customer) across 4 recipes
- [x] Team signals: horn warning for the cook, shout for the driver, an order board both see
- [x] Pressure to keep driving: pizzas cool in the rack, a rival gang steals orders and rams a parked truck (story 034)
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
