// PROTOTYPE - NOT FOR PRODUCTION
// Question: Does bad driving make the cook's job chaotic in a funny way, and does it push the two players to shout at each other?
// Date: 2026-12-12
// Every tuning value lives here, each with value, min, max and step. The game reads them live
// through tune.<name> (index.html); the tweak panel, an add-on, writes them back here.
// Units: metres, seconds, m/s and m/s². "Kitchen" values are felt in the truck's own frame.
window.CONFIG = {
  seed: 1, // every gameplay random call reads rng(), seeded from this (or ?seed= in the address)
  volume: { value: 0.5, min: 0, max: 1, step: 0.05 },

  // ---- The truck ----
  maxSpeed:     { value: 26, min: 10, max: 45, step: 0.5 },    // top speed on asphalt (m/s; 26 = 94 km/h)
  accel:        { value: 8, min: 2, max: 20, step: 0.5 },      // throttle (m/s², fades near top speed)
  brake:        { value: 16, min: 4, max: 40, step: 0.5 },     // full brake (m/s²)
  coastDrag:    { value: 0.8, min: 0, max: 5, step: 0.1 },
  offroadMax:   { value: 11, min: 4, max: 25, step: 0.5 },     // top speed on the gravel shoulder
  steerMax:     { value: 0.5, min: 0.1, max: 1, step: 0.01 },  // wheel lock at a standstill (rad)
  steerFalloff: { value: 9, min: 2, max: 40, step: 0.5 },      // lock = steerMax / (1 + speed / falloff): slower turns tighter
  steerRate:    { value: 1.8, min: 0.3, max: 6, step: 0.1 },   // how fast the wheel turns (rad/s)
  wheelbase:    { value: 3.6, min: 2, max: 6, step: 0.1 },
  gripMax:      { value: 13, min: 4, max: 30, step: 0.5 },     // most sideways pull the tyres give (m/s²)
  grip:         { value: 6, min: 1, max: 20, step: 0.5 },      // sideways slip dies away per second
  oilGrip:      { value: 0.6, min: 0, max: 5, step: 0.1 },
  oilSpin:      { value: 1.2, min: 0, max: 4, step: 0.1 },     // yaw kick from an oil slick (rad/s)
  suspK:        { value: 140, min: 20, max: 400, step: 5 },    // body spring
  suspC:        { value: 9, min: 1, max: 40, step: 0.5 },      // body damping
  rampLaunch:   { value: 0.3, min: 0, max: 0.8, step: 0.02 },  // launch vy = speed x this

  // ---- The route ----
  routeLength:  { value: 3200, min: 600, max: 8000, step: 100 }, // metres from start to finish
  deadline:     { value: 200, min: 60, max: 500, step: 5 },      // seconds to reach the finish
  roadHalf:     { value: 5.4, min: 3, max: 9, step: 0.1 },       // half the asphalt (three 3.6 m lanes)
  shoulder:     { value: 3.5, min: 1, max: 8, step: 0.1 },       // gravel between asphalt and fence
  curveStart:   { value: 3, min: 0, max: 40, step: 1 },          // bend amplitude at the start (m)
  curveEnd:     { value: 26, min: 0, max: 60, step: 1 },         // ... at the finish
  gapStart:     { value: 55, min: 15, max: 150, step: 1 },       // metres between hazards at the start
  gapEnd:       { value: 26, min: 10, max: 100, step: 1 },       // ... at the finish
  carSpeedMin:  { value: 11, min: 3, max: 25, step: 0.5 },
  carSpeedMax:  { value: 17, min: 3, max: 25, step: 0.5 },
  laneChange:   { value: 0.2, min: 0, max: 2, step: 0.05 },      // lane changes per car per second, after mid-route
  ramps:        { value: 3, min: 0, max: 6, step: 1 },           // full-width jumps in the last third

  // ---- Bumps (body kick, m/s) ----
  potholeKick:  { value: 4.5, min: 0, max: 12, step: 0.1 },     // at full speed
  speedBumpKick:{ value: 5.5, min: 0, max: 12, step: 0.1 },     // at full speed, each axle
  coneKick:     { value: 1.2, min: 0, max: 6, step: 0.1 },
  rumbleKick:   { value: 1.0, min: 0, max: 5, step: 0.1 },      // gravel judder

  // ---- The kitchen (felt in the truck's frame) ----
  inertia:      { value: 1.3, min: 0.2, max: 3, step: 0.05 },   // cartoon exaggeration of the truck's motion
  gravity:      { value: 14, min: 5, max: 30, step: 0.5 },      // floaty cartoon gravity in the kitchen
  bounce:       { value: 0.6, min: 0, max: 0.95, step: 0.05 },  // how much things rebound off a surface
  counterGrip:  { value: 6, min: 1, max: 30, step: 0.5 },       // push (m/s²) before a pizza starts sliding on the counter
  counterSlide: { value: 4, min: 0.5, max: 20, step: 0.5 },     // sliding friction on the counter
  floorGrip:    { value: 8, min: 1, max: 30, step: 0.5 },
  floorSlide:   { value: 6, min: 0.5, max: 20, step: 0.5 },
  cookGrip:     { value: 9, min: 1, max: 40, step: 0.5 },       // push the cook shrugs off (feet planted)
  stumbleJolt:  { value: 45, min: 10, max: 300, step: 5 },      // push that knocks the cook off balance
  dropJolt:     { value: 70, min: 10, max: 400, step: 5 },      // push that knocks the item out of their hands
  dropBump:     { value: 5, min: 0.5, max: 15, step: 0.1 },   // vertical jolt (m/s) that makes the cook drop it
  ovenEject:    { value: 60, min: 10, max: 400, step: 5 },      // push that throws the pizza off the oven
  rackSpill:    { value: 40, min: 10, max: 400, step: 5 },      // push that knocks a box out of the delivery rack
  rackSpillUp:  { value: 6, min: 1, max: 20, step: 0.5 },       // vertical jolt (m/s) that knocks a box out
  missSpeed:    { value: 0.6, min: 0.1, max: 3, step: 0.05 },   // a topping misses a pizza sliding faster than this (m/s)
  walkSpeed:    { value: 2.6, min: 1, max: 6, step: 0.1 },
  walkAccel:    { value: 20, min: 4, max: 60, step: 1 },

  // ---- Cooking and orders ----
  orders:       { value: 6, min: 1, max: 6, step: 1 },          // pizzas to box before the finish
  ovenTime:     { value: 6, min: 2, max: 20, step: 0.5 },
  burnTime:     { value: 13, min: 5, max: 40, step: 0.5 },
  countdown:    { value: 3, min: 0, max: 5, step: 1 },
};
