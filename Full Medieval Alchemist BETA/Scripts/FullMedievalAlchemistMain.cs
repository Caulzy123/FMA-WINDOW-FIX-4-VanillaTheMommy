/* 
 * NAMESPACE: FullMedievalAlchemistMod
 * PURPOSE: Groups related mod scripts into a single namespace for easy reference.
 * AUTHOR: SillyPrincess
 * DATE OF CREATION: 05/11/25
 */
 
/*
 * CLASS: FullMedievalAlchemistMain
 * PURPOSE: Main entry path for Daggerfall's mod handler and handles mod logic
 */


using UnityEngine;
using FullSerializer;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.Entity;
using DaggerfallWorkshop.Game.Utility;
using DaggerfallWorkshop.Game.Utility.ModSupport;
using DaggerfallWorkshop.Game.Utility.ModSupport.ModSettings;
using DaggerfallWorkshop.Game.MagicAndEffects.MagicEffects;
using DaggerfallWorkshop.Game.MagicAndEffects;
using DaggerfallWorkshop.Game.UserInterfaceWindows;
using DaggerfallWorkshop.Game.Questing;
using DaggerfallWorkshop.Game.Items;
using DaggerfallWorkshop.Utility;
using DaggerfallWorkshop.Utility.AssetInjection;
using DaggerfallConnect;
using DaggerfallConnect.Utility;
using DaggerfallConnect.Arena2;
using DaggerfallConnect.Save;
using Wenzil.Console;
using System;
using System.Collections;
using System.Collections.Generic;


namespace FullMedievalAlchemistMod
{
   public class FullMedievalAlchemistMain : MonoBehaviour
   {

        public static FullMedievalAlchemistMain Instance; //Instanced reference for this class

        private static Mod mod; //Mod object from initParams
        private static ModSettings fmaSettings; //Settings pulled from the launcher settings screen

        private static String keyInput; //The string pulled from mod settings that defines the key that activates the FAI

        private static bool isFaiOpen = false;
        public Texture2D BaseFaiTexture;






        /*
         * METHOD: Init()
         * ARGUMENTS:
         *  initParams - parameters passed to the mod to define its existence in Unity
         * RETURN: void
         * ACTIONS:
         *  Sets mod to the Mod extracted from initParams
         *  Pulls mod settings
         *  Creates a new GameObject with the name of the mod in memory
         *  Adds a component of type this (FullMedievalAlchemistMain) to the instantiated GameObject
         *  Marks mod as ready to run
         */

        [Invoke(StateManager.StateTypes.Start)] //Unity magic to start the process
        public static void Init(InitParams initParams)
        {
            //Pull the mod and settings
            mod = initParams.Mod;
            fmaSettings = mod.GetSettings();

            //Make a game object and add this script to it as a component
            var go = new GameObject(mod.Title);
            go.AddComponent<FullMedievalAlchemistMain>();

            //Sequentially pull mod settings...
            keyInput = mod.GetSettings().GetValue<String>("Input_Settings", "Activation_Key");

            mod.IsReady = true;
        }



        /*
         * METHOD: Start()
         * RETURN: void
         * ACTIONS:
         *  Sets instance to this object
         *  Pulls assets
         */

        private void Start()
        {
            Instance = this;


            //Pull assets
            ModManager modManager = ModManager.Instance;

            //Pull Textures
            modManager.TryGetAsset("mockup", false, out BaseFaiTexture);
        }



        /*
         * METHOD: Update()
         * RETURN: void
         * ACTIONS:
         *  Runs mod logic every frame, namely:
         *  Checks to see if a new FullAlchemicalInterface needs to be opened
         */

        private void Update()
        {
            // CAULZY - added tracking check
            isFaiOpen = (DaggerfallUI.UIManager.TopWindow is FullAlchemicalInterface);

            // 1. SAFETY GATE: If any window is open (like the Save Menu) and it's NOT our mod, stop immediately!
            if (DaggerfallUI.UIManager.WindowCount > 0 && !isFaiOpen)
                return;

            // 2. INPUT CHECK: Only scan for keyboard inputs if the player passed the safety gate above
            if (InputManager.Instance.AnyKeyDown)
            {
                KeyCode temp = InputManager.Instance.LastKeyDown;
                
                // 3. EXECUTION: Open the interface only if the key matches and it isn't already active
                if (temp.ToString() == keyInput && !isFaiOpen)
                {
                    FullAlchemicalInterface faInterface = new FullAlchemicalInterface(DaggerfallUI.UIManager);
                    DaggerfallUI.UIManager.PushWindow(faInterface);
                    DaggerfallUI.SetMidScreenText(temp.ToString());
                }
            }
        }
    }
}