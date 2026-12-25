using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    internal enum MsgButtons { None, OkCancel, YesNo, YesNoCancel }
    internal enum MsgResult { None, Ok, Cancel, Yes, No }
    internal enum MsgIcon { Information, Question, Warning, Error }

    // The app's messages and questions as dialogs. A message has no buttons, only the X; a question
    // closed with X or Escape is answered like Cancel, else No.
    internal static class MessageBox
    {
        // defaultButton: the index of the button that has the focus and answers Enter.
        internal static Task<MsgResult> Show(Window owner, string title, string text, MsgButtons buttons = MsgButtons.None,
            MsgIcon icon = MsgIcon.Information, int defaultButton = 0) =>
            Create(title, text, buttons, icon, defaultButton).Show<MsgResult>(owner);

        internal static Dialog Create(string title, string text, MsgButtons buttons = MsgButtons.None, MsgIcon icon = MsgIcon.Information, int defaultButton = 0)
        {
            var choices = Buttons(buttons);
            var dialog = new Dialog(title, Shape(icon), Tone(icon))
            {
                Content = DialogText.Build(text),
                Dismissed = choices.Contains(MsgResult.Cancel) ? MsgResult.Cancel : choices.Contains(MsgResult.No) ? MsgResult.No : MsgResult.None,
            };
            for (int i = 0; i < choices.Count; i++)
            {
                MsgResult result = choices[i];
                dialog.AddButton(result == MsgResult.Ok ? "OK" : result.ToString(), () => result, i == defaultButton);
            }
            return dialog;
        }

        static List<MsgResult> Buttons(MsgButtons buttons)
        {
            switch (buttons)
            {
                case MsgButtons.OkCancel: return new List<MsgResult> { MsgResult.Ok, MsgResult.Cancel };
                case MsgButtons.YesNo: return new List<MsgResult> { MsgResult.Yes, MsgResult.No };
                case MsgButtons.YesNoCancel: return new List<MsgResult> { MsgResult.Yes, MsgResult.No, MsgResult.Cancel };
                default: return new List<MsgResult>();
            }
        }

        static IconShape Shape(MsgIcon icon) => icon == MsgIcon.Question ? Icons.Help : icon == MsgIcon.Warning ? Icons.Warning : icon == MsgIcon.Error ? Icons.Error : Icons.Information;

        static Brush Tone(MsgIcon icon) => icon == MsgIcon.Warning ? Visuals.Warning : icon == MsgIcon.Error ? Visuals.Red : Visuals.Blue;
    }
}
