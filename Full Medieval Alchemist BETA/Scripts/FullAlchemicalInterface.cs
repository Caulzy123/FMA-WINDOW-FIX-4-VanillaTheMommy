/*
 * CLASS: FullAlchemicalInterface
 * PURPOSE: Creates a GUI which controlls casting spells and removing ingredients/gold
 */

using UnityEngine;
using DaggerfallWorkshop.Utility;
using DaggerfallWorkshop.Game.UserInterface;
using DaggerfallWorkshop.Game.Entity;
using DaggerfallWorkshop.Game.Items;
using DaggerfallWorkshop.Game.Serialization;
using DaggerfallWorkshop.Game.MagicAndEffects.MagicEffects;
using DaggerfallWorkshop.Game.MagicAndEffects;
using DaggerfallWorkshop.Utility;
using DaggerfallWorkshop.Game.Entity;
using DaggerfallWorkshop.Game.UserInterfaceWindows;
using DaggerfallWorkshop.Game.Serialization;
using DaggerfallWorkshop.Game.Utility;
using DaggerfallWorkshop.Game.MagicAndEffects.MagicEffects;
using DaggerfallWorkshop.Game.Formulas;
using DaggerfallWorkshop.Game.Items;
using DaggerfallWorkshop.Game.Entity;
using FullSerializer;
using System;
using System.IO;
using System.Collections.Generic;
using DaggerfallWorkshop.Game.UserInterface;
using DaggerfallWorkshop.Game.MagicAndEffects;
using DaggerfallWorkshop.Game.Formulas;
using DaggerfallWorkshop.Game.Entity;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Utility;
using DaggerfallConnect.Save;
using DaggerfallConnect.Arena2;
using System.Linq;
using System.Collections.Generic;
using DaggerfallWorkshop;

namespace FullMedievalAlchemistMod
{
    public class FullAlchemicalInterface : DaggerfallPopupWindow
    {
        private Panel mainPanel; //The main container/panel for the FAI
        private ListBox spellList; //List of valid spells
        private String spellToCast = null; //The spell targeted in the FAI
        private Texture2D baseTexture; //The background texture for the FAI

        private PlayerEntity player; //Reference to the player for inventory and magic manipulation



        /*
         * METHOD: FullAlchemicalInterface(IUserInterfaceManager)
         * ARGUMENTS:
         *  uiManager - the current UI manager, most likely the NativePanel in execution
         * RETURN: 
         *  FullAlchemicalInterface - A reference to this object
         * ACTIONS:
         *  Serves as the constructor
         */

        public FullAlchemicalInterface(IUserInterfaceManager uiManager)
                : base(uiManager)
        {

        }




        /*
         * OVERRIDE: Setup()
         * RETURN: void
         * ACTIONS:
         *  Runs the parent class (DaggerfallButton) setup process
         *  Sets spellToCast to an invalid spell
         *  Loads baseTexture with the texture pulled in FullMedievalAlchemistMain (BaseFaiTexture)
         *  Creates a new panel via DaggerfallUI.AddPanel(rect,Panel)
         *  Calls SetupFeatures to add buttons and menues to mainPanel
         */

        protected override void Setup()
        {
            base.Setup();

            spellToCast = "wrong";

            // Load textures
            baseTexture = FullMedievalAlchemistMain.Instance.BaseFaiTexture;

            // This makes the background "transparent" instead of a blank black screen when opening this window.
            ParentPanel.BackgroundColor = ScreenDimColor;

            Rect mainPanelRect = new Rect(0, 0, 125, 100);

            mainPanel = DaggerfallUI.AddPanel(mainPanelRect, NativePanel);

            // Setup native panel background
            mainPanel.BackgroundColor = Color.red;
            mainPanel.BackgroundTexture = baseTexture;
            mainPanel.HorizontalAlignment = HorizontalAlignment.Center;
            mainPanel.VerticalAlignment = VerticalAlignment.Middle;

            SetupFeatures();
        }




        /*
         * OVERRIDE: SetupFeatures()
         * RETURN: void
         * ACTIONS:
         *  Defines the cast button and adds it to mainPanel
         *      Define size, position, tooltip, and the click sound
         *      Hook a mouseClickListener into the button (ExitButton_OnMouseClick)
         *  Defines the spell list and adds it to mainPanel
         *      Define size, position, and number of rows
         *      Hook a onSelectItem Listener into the list (SpellsListBox_OnSelectItem)
         *      Add valid spell names to spellList:
         *          Recall
         *          etc...
         */

        protected void SetupFeatures()
        {
            // Define and load in the exit button
            Button exitButton = DaggerfallUI.AddButton(new Rect(70, 78, 43, 17), mainPanel);
            exitButton.ToolTip = defaultToolTip;
            exitButton.ToolTipText = "Exit";
            exitButton.OnMouseClick += ExitButton_OnMouseClick;
            exitButton.ClickSound = DaggerfallUI.Instance.GetAudioClip(SoundClips.ButtonClick);


            // Define and load in the spell selection list
            spellList = new ListBox();
            spellList.Position = new Vector2(14, 19);
            spellList.Size = new Vector2(40, 100);
            spellList.RowsDisplayed = 16;
            spellList.OnSelectItem += SpellsListBox_OnSelectItem;
            ListBox.ListItem listItem;
            spellList.AddItem("Recall", out listItem);

            mainPanel.Components.Add(spellList);
        }




        /*
         * ADDON: ExitButton_OnMouseClick(BaseScreenComponent,Vector2)
         * ARGUMENTS:
         *  sender - the component that called this click event
         *  position - the x,y position of the mouse when it clicked
         * RETURN: void
         * ACTIONS:
         *  Compares spellToCast to all of the available spells
         *  If a match is found, the neccesary ingredients are searched for in the player's inventory
         *  In which case, the selected spell is loaded is put ready to cast
         *  Otherwise, middletext displays showing the missing ingreds
         */

        private void ExitButton_OnMouseClick(BaseScreenComponent sender, Vector2 position)
        {
            // First, pull the effectBroker and make an enumerable with all of the standard spells
            var effectBroker = GameManager.Instance.EntityEffectBroker;
            IEnumerable<SpellRecord.SpellRecordData> standardSpells = effectBroker.StandardSpells;

            foreach (SpellRecord.SpellRecordData standardSpell in standardSpells)
            {
                // Filter internal spells starting with exclamation point '!'
                if (standardSpell.spellName.StartsWith("!"))
                    continue;

                // Get effect bundle settings from classic spell, which contains elements like the effect's name (i.e. "Recall")
                EffectBundleSettings bundle;
                if (!effectBroker.ClassicSpellRecordDataToEffectBundleSettings(standardSpell, BundleTypes.Spell, out bundle))
                    continue;

                // See if the selected spell matches the name of any standard spells
                if (standardSpell.spellName == spellToCast)
                {
                    // Pull the player
                    EntityEffectManager playerEffectManager = GameManager.Instance.PlayerEffectManager;
                    PlayerEntity player = GameManager.Instance.PlayerEntity;
                    ItemCollection playerInventory = player.Items;

                    #region [DO NOT PUBLISH] Item Consumption Emulation 

                    bool foundBamboo = false; // Will change later, used for basic ingred consumption emulation

                    for (int i = 0; i < playerInventory.Count && !foundBamboo; i++)
                    {
                        if (playerInventory.GetItem(i).ItemName == "Bamboo")
                        {
                            foundBamboo = true;
                            playerInventory.RemoveOne(playerInventory.GetItem(i));
                        }
                    }

                    if (playerEffectManager && foundBamboo)
                    {
                        playerEffectManager.SetReadySpell(new EntityEffectBundle(bundle, GameManager.Instance.PlayerEntityBehaviour), true);
                        DaggerfallUI.Instance.PopToHUD();
                    }
                    else
                    {
                        spellToCast = "No Bamboo :(";
                        continue;
                    }

                    #endregion
                }
            }


            // Set a midtext showing the spell selected
            DaggerfallUI.SetMidScreenText(spellToCast);

            // Get outta here
            CloseWindow();
        }




        /*
         * ADDON: SpellsListBox_OnSelectItem()
         * RETURN: void
         * ACTIONS:
         *  Loads the selected text into spellToCast for use when the cast button is clicked
         */

        private void SpellsListBox_OnSelectItem()
        {
            spellToCast = spellList.GetItem(spellList.SelectedIndex).textLabel.Text;
        }
    }
}