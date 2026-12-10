using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using Photon.Pun;
using UnityEngine;

namespace MinModMenu
{
    [BepInPlugin("dk.dit.navn.minmodmenu", "MinModMenu", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        // Felter vi prøver at ændre, hvis de findes i din spilversion
        static readonly string[] JumpFields =
        {
            "maxJumpSpeed", "jumpMultiplier", "fastJumpMultiplier", "slowJumpMultiplier"
        };

        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic |
                                 BindingFlags.Instance | BindingFlags.Static;

        bool showMenu = true;
        bool boost;
        float boostAmount = 1.3f;
        Rect window = new Rect(20, 20, 300, 190);

        Type playerType;
        PropertyInfo instanceProp;
        FieldInfo instanceField;
        readonly Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>();
        readonly Dictionary<string, float> originals = new Dictionary<string, float>();
        bool applied;
        string status = "Starter...";

        void Awake()
        {
            // I din version hedder klassen GTPlayer (ikke Player)
            playerType = Type.GetType("GorillaLocomotion.GTPlayer, Assembly-CSharp");
            if (playerType == null)
            {
                status = "GTPlayer ikke fundet";
                Logger.LogError("Kunne ikke finde GorillaLocomotion.GTPlayer");
                return;
            }

            instanceProp = playerType.GetProperty("Instance", All) ?? playerType.GetProperty("instance", All);
            if (instanceProp == null)
                instanceField = playerType.GetField("_instance", All) ?? playerType.GetField("instance", All);

            foreach (var name in JumpFields)
            {
                var f = playerType.GetField(name, All);
                if (f != null && f.FieldType == typeof(float) && !f.IsStatic)
                {
                    fields[name] = f;
                    Logger.LogInfo("Fandt felt: " + name);
                }
            }
            status = fields.Count > 0 ? "Klar" : "Ingen hop-felter fundet";
        }

        bool InPrivateRoom()
        {
            return PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
                   && !PhotonNetwork.CurrentRoom.IsVisible;
        }

        object GetPlayer()
        {
            if (playerType == null) return null;
            if (instanceProp != null) return instanceProp.GetValue(null, null);
            if (instanceField != null) return instanceField.GetValue(null);
            return null;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) showMenu = !showMenu;
            if (Input.GetKeyDown(KeyCode.F2)) DumpFields();

            var p = GetPlayer();
            if (p == null || fields.Count == 0) return;

            bool active = boost && InPrivateRoom();

            if (active)
            {
                foreach (var kv in fields)
                {
                    if (!originals.ContainsKey(kv.Key))
                        originals[kv.Key] = (float)kv.Value.GetValue(p);
                    kv.Value.SetValue(p, originals[kv.Key] * boostAmount);
                }
                applied = true;
            }
            else if (applied)
            {
                foreach (var kv in fields)
                    if (originals.ContainsKey(kv.Key))
                        kv.Value.SetValue(p, originals[kv.Key]);
                applied = false;
            }
        }

        // Skriver alle float-felter i GTPlayer til BepInEx\LogOutput.log
        void DumpFields()
        {
            if (playerType == null) return;
            foreach (var f in playerType.GetFields(All))
                if (f.FieldType == typeof(float))
                    Logger.LogInfo("GTPlayer float: " + f.Name);
            status = "Felter skrevet til loggen";
        }

        void OnGUI()
        {
            if (!showMenu) return;
            window = GUI.Window(0, window, DrawWindow, "Mod Menu (F1)");
        }

        void DrawWindow(int id)
        {
            GUILayout.Label(InPrivateRoom() ? "Privat rum: mods aktive" : "Ikke i privat rum: mods slået fra");
            GUILayout.Label("Status: " + status);
            boost = GUILayout.Toggle(boost, "Hop/fart boost");
            GUILayout.Label("Styrke: " + boostAmount.ToString("0.00"));
            boostAmount = GUILayout.HorizontalSlider(boostAmount, 1f, 2f);
            GUILayout.Label("F2 = skriv felter til log");
            GUI.DragWindow();
        }
    }
}
