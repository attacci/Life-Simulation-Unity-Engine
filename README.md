# **Life Sim Engine - 0.1.0**



This project is made with the sole purpose of giving a solid and quick base for game developers interested in creating a life simulation game or a game that incorporates certain aspects of a life simulation one.



#### Dependencies:



* **Unity 6.7+**
* **AI Navigation** package



### Quick Start



To create a quick scene and see the engine for yourself, while also getting familiar with how this framework works, follow the next steps:



### Interactions Setup



Before you add anything into a scene, you'll have to create the interactions for the objects to advertise.



1. Right click in Unity's file explorer, go to **Create > Smart Social AI > Smart Interaction**
2. Name the interaction as you desire. (e.g., Watch TV.)
3. Input the action's name or the displayed in-game text in the field **Action Name.** This can be the same name as the file.
4. Only mark **Is Continuous** as true if it's an action that will persist until the NPCs needs are fulfilled. (Like sleeping in a bed.)
5. Input the duration of the action in seconds. (This field will be ignored if **Is Continuous** is marked as true.)
6. Input the cooldown of the action in seconds, this will make the NPC unable to use that same interaction for the time specified after the interaction is executed.
7. Input **Active Commitment Bonus.** This value is the score given to the interaction in the brain of an NPC when said NPC is currently executing that interaction, the higher it is, the harder it will be for the NPC to leave it in favor of another slightly better option.
8. Specify the **Application Mode.** *Gradual Over Time* gives the NPC the promised needs as the interaction progresses until the action ends, having given the NPC the advertised needs*. On Completion* only gives the NPC the promised needs when the NPC completes the interaction.
9. Add the **Need Effects** you'd like for the interaction to advertise. If the interaction **Is Continuous, Total Change** will become the constant addition to the NPC's need until the interaction is cancelled. (Make sure to add a nice value of total change, or otherwise, NPCs might not be too interested on them)
10. You can insert the animation clip you want the NPC to play when executing this interaction. (Optional.)
11. You can insert the avatar mask you want to restrict the animation clip to. (Optional.)
12. In case of animation, you can specify how quickly you want the animation clip to blend in and out measured in seconds.
13. Custom logic is supported if you want to add a specific event happening when this interaction plays out. More on that later.



Once you've added the interactions you desire, you can continue on to actually making the test.





### Scene Setup



1. In a new scene create these following GameObjects:

   1. A floor for the NPC to walk on. (A rectangle.)
   2. Two objects which will be the entities the NPC may interact with. (Can be whatever shape you desire.)
   3. The NPC itself. (Can be a capsule.)
   4. An empty GameObject which will be the scheduler, or the manager of the NPCs that instantiate in this scene, in this case, only one.
2. Create a child for each interactable object. Name each child "Anchor".
3. The anchors will be where the NPC paths to when it desires to use said object. Make sure the anchors are in a reachable place for the NPC, or it may cause unexpected behavior.
4. In the floor GameObject, add the following components:

   1. NavMesh Surface (from AI Navigation, if you haven't installed it, install it in Package Manager)
5. Hit bake in the floor's NavMesh Surface component, and you should be seeing blue on the surface of the rectangle.
6. In the NPC GameObject, add the following components:

   1. Utility Brain (from Life Sim Engine)
   2. Smart Interaction Runner (from Life Sim Engine)
   3. Need System (from Life Sim Engine)
   4. Basic Ai Actor (from Life Sim Engine)
   5. Nav Mesh Agent (from AI Navigation)
7. In the interactable GameObjects, add the following components. (In the **Parent Object, not** the **Anchors**.):

   1. Smart Object (from Life Sim Engine)
8. In the Smart Object scripts, add an offer for each one.
9. Plug the respective interactions for each Smart Object, enabling said interactions in the process. (If you leave the **Enabled** checkbox unchecked, these interactions will not be advertised to NPCs.)
10. In the Smart Object scripts, add a slot for each one.
11. Name the slots (e.g., Front, Side, Back.)
12. Plug the respective anchors.
13. If the interaction isn't exclusive to one NPC at a time, allow multiple observers in the slot.
14. In the Scheduler GameObject add the following components:

    1. Utility Brain Scheduler (from Life Sim Engine)
15. If you don't want to wait until the NPC needs are drained, drain them artificially in their Need System script by dragging down the slider of the need one of your objects can satisfy, and then, the NPC will spark into action.



Now, the scene should be running fine with the NPC staying still when it's doing okay, and going to the objects when certain needs are lowered.



### Troubleshooting



##### My NPC stays still



* It could be that the NPC doesn't have the means to move, which means it's lacking a Nav Mesh Agent, or a baked NavMesh Surface.
* It could be that the NPC is lacking the need to move, which means it's lacking the Need System script.
* It could be unexpected behavior from lacking the full needed script set. (Utility Brain, Smart Interaction Runner, Need System, Basic Ai Actor and Nav Mesh Agent.)
* It could be that the NPC isn't interested in any offer at that moment and has decided to remain idle. If the offers aren't valuable enough, the NPC won't move. Try playing with the Need Deltas in the interactions of your scene, and lowering the NPCs need bars.



*The logs in the Debug Log expose the interactions registered by the NPCs in the scene, and how it scored in their brain. This can be of help, but you can access the code and comment the line out if you don't need the logs anymore.*





### What does each script do?



You can change anything in this engine to your heart's desire, the engine is made to be adapted to **your** games, not the other way around.



##### Data \& Interfaces



###### Needs



* **NeedDelta:** Simple struct that holds the **NeedType** and **TotalChange**. Used for **SmartInteractions** reward system.
* **NeedType:** Simple enum with all the types of needs. This can be changed freely into a completely new set of needs.



###### AI (NPCs)



* **IAiActor:** The interface holding the functions needed for the engine to understand the NPC and its needs. **SmartInteractionRunner** and **UtilityBrain** are the main users of this script. This is the connection between your game's NPC script and the engine; Use it to integrate the engine into an existing game more easily.



###### Interactions



* **SmartInteraction:** The template to all your interactions. Holds the enum **NeedApplicationMode**. This ScriptableObject holds all the values that an interaction should or may have.
* **SmartActionBehavior:** The template to the custom modifications you'd want to run in an action. If you want to do something like playing an animation on an object, or broadcasting an event when the interaction holding a behavior inheriting from this class is executed, this is what you'd need. This holds the lifecycle methods similar to a MonoBehaviour.

  * *OnEnter():* Is called when the interaction executes the script.
  * *OnTick():* Is called every frame the interaction is running.
  * *OnExit():* Is called when the interaction ends.





##### World/Props



###### Interactions



* **InteractionSlot:** This is used by **SmartObject** to communicate where the NPC can interact with the object.
* **SmartObjectRegistry:** Static dictionary to which every **SmartObject** in the scene reports at birth and death for registration or its deletion from the registry. It is used by **UtilityBrain** when sorting through possible offers.
* **SmartObject:** Main script that bundles slots and offers, it makes any object a **SmartObject** with its own interactions and slots. NPCs ask the **SmartObject** for the best possible slot and the valid offers, and **SmartObject** will do the logic.



##### AI \& Execution



###### Interactions



* **SmartInteractionRunner:** The script that holds all the logic to executing an interaction to completion. It handles the pathing, animation, and the **SmartActionBehavior** lifecycle method calls.



###### AI (NPCs)



* **BasicAiActor:** This is a simple AI Manager written to be an example of how **IAiActor** can be used to get the NPCs running. It is advised to build on top of this if you don't have an existing NPC script.
* **NeedSystem:** Script that manages the NPC's needs. It holds the class **NeedState** which bundles **NeedType** and a float that specifies its current value, unique to each NPC. The script holds the functions for modifying and getting the current needs of said NPC.
* **UtilityBrain:** This script's objective is to gather offers, sort them based on the NPC's individual context and set the NPC into action if it finds it convenient or possible, otherwise, it will keep the NPC idle.
* **UtilityBrainScheduler:** This is the main manager of all NPCs in the scene. It schedules for all brains to run at a certain time instead of letting the brains run independently. This was done so the simulation could support a bigger number of NPCs running in a scene without dropping too much framerate.
* **NpcAnimationManager:** Optional script that already runs fine with the rest of the engine's code. It handles animation and blending.



Happy Developing c:





