using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The yes/no question: a clone of the uncle's question before the journey (mainMenu.pauseUI[15],
    // "UI Root/UncleStuff": the label "Restart" and the buttons "Accept" and "Back", whose UIButton
    // calls Scene1_Logic.UncleJoinJourney or UncleDontJoinJourney). The clone's buttons call
    // the mod instead, and it stops the game the same way: Time.timeScale 0, both MouseLooks off, the
    // cursor free, the pause menu blocked; the answer undoes it as UncleJoinJourney does.
    internal sealed class YesNoQuestion
    {
        const int UncleQuestion = 15;
        readonly string owner, panelName;
        GameObject panel;
        UILabel text, yes, no;
        string line = "";
        mainMenu menu;
        Action<bool> answer;

        // owner: the mod in the log; panelName: the clone's object name (the debug console finds it by it).
        internal YesNoQuestion(string owner, string panelName)
        {
            this.owner = owner;
            this.panelName = panelName;
        }

        internal bool IsOpen { get { return panel != null && panel.activeSelf; } }

        internal bool Open(string offer, Func<bool, string> onAnswer)
        {
            answer = b => onAnswer(b);
            if (panel == null && !Build()) { return false; }
            line = offer;
            Texts();
            panel.SetActive(true);
            menu.restrictPause = true;
            Time.timeScale = 0f;
            Look(false);
            menu.lockCursor = false;
            Screen.lockCursor = false;
            return true;
        }

        internal void Close()
        {
            if (panel != null) { panel.SetActive(false); }
            if (menu == null) { return; }
            Time.timeScale = 1f;
            Look(true);
            menu.lockCursor = true;
            Screen.lockCursor = true;
            menu.restrictPause = false;
        }

        // The texts again every frame the panel is shown, in case a script of the cloned widgets
        // writes its own.
        internal void Refresh()
        {
            if (panel != null && panel.activeSelf) { Texts(); }
        }

        void Texts()
        {
            if (text != null && text.text != line) { text.text = line; }
            if (yes != null && yes.text != "Yes") { yes.text = "Yes"; }
            if (no != null && no.text != "No") { no.text = "No"; }
        }

        void Look(bool on)
        {
            Camera cam = Camera.main;
            if (cam == null) { return; }
            MouseLook look = cam.GetComponent(typeof(MouseLook)) as MouseLook;
            if (look != null) { look.enabled = on; }
            MouseLook body = cam.transform.parent != null ? cam.transform.parent.GetComponent(typeof(MouseLook)) as MouseLook : null;
            if (body != null) { body.enabled = on; }
        }

        bool Build()
        {
            menu = UnityEngine.Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null || menu.pauseUI == null || menu.pauseUI.Length <= UncleQuestion || menu.pauseUI[UncleQuestion] == null) { return false; }
            Transform template = menu.pauseUI[UncleQuestion].transform;
            if (template.name != "UncleStuff") { Log(Level.Warn, owner + ": question template is " + template.name); }
            panel = MenuKit.Clone(template, template.parent);
            panel.name = panelName;
            MenuKit.StripTree(panel);
            Transform label = MenuKit.Child(panel.transform, "Restart");
            Transform accept = MenuKit.Child(panel.transform, "Accept");
            Transform back = MenuKit.Child(panel.transform, "Back");
            text = label != null ? label.GetComponent(typeof(UILabel)) as UILabel : null;
            yes = accept != null ? accept.GetComponentInChildren(typeof(UILabel)) as UILabel : null;
            no = back != null ? back.GetComponentInChildren(typeof(UILabel)) as UILabel : null;
            if (text != null) { text.supportEncoding = false; }
            if (accept != null) { MenuClick.On(accept.gameObject).Clicked = () => answer(true); }
            if (back != null) { MenuClick.On(back.gameObject).Clicked = () => answer(false); }
            panel.SetActive(false);
            Log(Level.Debug, owner + ": question built (label " + (text != null) + ", yes " + (accept != null) + ", no " + (back != null) + ")");
            return accept != null && back != null;
        }
    }
}
