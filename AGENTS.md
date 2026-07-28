# \# Physics Architecture \& AI Developer Protocol

# \*\*Project:\*\* Getting Over It - Style Physics Character Controller

# \*\*Engine:\*\* Unity 6 / 2022.3+ (New Input System, PhysX 4.1+)

# 

# \---

# 

# \## 1. Core Philosophy \& Design Invariants

# This project is a physics-driven platformer featuring a rolling sphere and a high-force gimbaled appendage used for vaulting, climbing, and propelling the character. When generating or refactoring code, all human developers and AI assistants MUST preserve the invariant physics rules detailed below. \*\*Do not attempt to "simplify" or conventionalize the joint hierarchy or reaction-force countermeasures.\*\*

# 

# \---

# 

# \## 2. Input Mapping Protocol

# The project utilizes Unity's \*\*New Input System\*\*. All movement and camera controls must strictly adhere to the following mapping schema across Gamepad and Keyboard/Mouse:

# 

# | Action | Gamepad (Primary) | Keyboard / Mouse (Secondary) | Behavior Description |

# |---|---|---|---|

# | \*\*Move Ball\*\* | Left Stick | `W` `A` `S` `D` | Applies linear force / torque to roll the player sphere relative to camera view. |

# | \*\*Move Appendage\*\* | Right Stick | Arrow Keys / `I` `J` `K` `L` | Controls appendage pitch (up/down) and yaw alignment (left/right). |

# | \*\*Rotate Camera\*\* | LB / RB (`LeftShoulder` / `RightShoulder`) | `Q` / `E` (or Mouse X) | Orbit camera yaw rotation left and right around the player sphere. |

# | \*\*Mute Appendage\*\* | LT (`LeftTrigger` held) | `Left Shift` (held) | Phases appendage through terrain (`isTrigger = true`) while retaining motor power. |

# | \*\*Reset / Respawn\*\* | Select (`Select` / `View` / `Share`) | `R` Key | Returns sphere and appendage to initial spawn coordinates and zeroes velocity. |

# | \*\*Jump (Optional)\*\* | Button South (`A` / `Cross`) | `Spacebar` | Applies vertical impulse force when grounded. |

# 

# \---

# 

# \## 3. Critical Physics Architecture (DO NOT REFACTOR)

# 

# \### 3.1 Sibling Hierarchy \& Transform Isolation

# \* The `Player Sphere` and `Appendage` MUST exist as separate \*\*sibling roots\*\* in the scene hierarchy.

# \* \*\*NEVER make the appendage a child of the player sphere.\*\* Childing a dynamic `Rigidbody` to a rapidly spinning sphere creates infinite feedback loops between Unity's Transform hierarchy and the PhysX solver, causing rotational drift and explosive jitter.

# 

# \### 3.2 High-Force Joint \& Solver Precision

# \* The appendage is linked to the sphere via a `ConfigurableJoint` utilizing `Slerp Drive` with an active spring strength of `25,000+` and damping of `4,500+`.

# \* To prevent high-speed vaulting impacts from stretching or separating the joint, both Rigidbodies MUST enforce extreme solver precision upon initialization in `Start()`:

# 

# ```csharp

# playerRb.solverIterations = 25;

# playerRb.solverVelocityIterations = 25;

# armRigidbody.solverIterations = 25;

# armRigidbody.solverVelocityIterations = 25;

# 

# armJoint.projectionMode = JointProjectionMode.PositionAndRotation;

# armJoint.projectionDistance = 0.005f;

# armJoint.projectionAngle = 0.5f;

# armJoint.enablePreprocessing = false;

# ```

# 

# \---

# 

# \## 4. Center of Mass \& Kinematic Isolation Rule

# \*\*Core Requirement:\*\* The center of mass must reside strictly in the player ball. Spinning or swinging the appendage in the air MUST NOT cause the ball to roll, slide, or displace due to joint reaction forces.

# 

# \### 4.1 Center of Mass Constraint

# \* The player sphere's Rigidbody must maintain its default center of mass at its exact geometric origin `(0, 0, 0)`.

# \* Do NOT apply external Center of Mass offsets to the sphere to compensate for the arm's weight.

# 

# \### 4.2 Anti-Reaction Force Countermeasures (Airborne Isolation)

# By default, Newton's Third Law inside Unity's PhysX engine causes a heavy, motor-driven appendage to exert equal and opposite reaction torque and linear centrifugal force back onto the connected sphere. To satisfy the requirement that \*\*spinning the appendage does not move the ball\*\*, scripts must apply active counter-physics when the appendage tip is not touching the ground (`!isTipGrounded`):

# 

# 1\. \*\*Reaction Torque Cancellation:\*\* When the appendage is swinging without ground contact, the sphere's horizontal angular velocity must be actively clamped or dampened to zero:

# 

# ```csharp

# // Strip out horizontal wheel-spin caused by arm reaction torque

# Vector3 verticalSpinOnly = Vector3.Project(playerRb.angularVelocity, Vector3.up);

# playerRb.angularVelocity = Vector3.Lerp(playerRb.angularVelocity, verticalSpinOnly, Time.fixedDeltaTime \* 20f);

# playerRb.angularDrag = 50f;

# ```

# 

# 2\. \*\*Centrifugal Force Cancellation:\*\* If high-speed arm rotation generates linear drift on the sphere, apply an exact physical counter-force `F\_counter = -F\_joint` or temporarily lock linear constraints along the X/Z planes until ground impact is detected.

# 3\. \*\*Grounded Propulsion Exception:\*\* The moment the appendage tip collides with solid terrain (`isTipGrounded == true`), all reaction dampeners must instantly release, allowing the kinetic energy of the arm to catapult the sphere into the air.

# 

# \---

# 

# \## 5. Safe-Unmute Phasing Mechanics

# \* \*\*Mute Active (`LT` / `Left Shift`):\*\* When held, set all appendage colliders to `isTrigger = true` and lower material opacity to `0.3`. This allows the player to swing the lever freely through solid geometry to reposition. \*\*Joint motor power is NEVER disabled during mute.\*\*

# \* \*\*Safe Unmute Protocol:\*\* Releasing the mute button enters a `pendingUnmute` state. Solid physics collisions (`isTrigger = false`) and full opacity MUST NOT be restored immediately if the arm is clipping inside geometry. The script must query `Physics.OverlapBox` every physics step and restore solid collisions \*\*only after the appendage has completely exited all solid environment meshes\*\*. Never force-unmute inside a collider.

