using ResolverMaster.Core.App;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Update;
using UnityEngine;

namespace ResolverMaster.Core.UI
{
    /// <summary>CM-002: the blocking screen of the forced update: title, two lines and "Update", above everything.</summary>
    public sealed class UpdateRequiredPanel
    {
        readonly AppServices _ctx;
        readonly DialogPanel _dialog;

        public bool Visible => _dialog.Visible;

        public UpdateRequiredPanel(AppServices ctx, RectTransform root)
        {
            _ctx = ctx;
            _dialog = new DialogPanel(ctx, root, "UpdateRequired", LocKeys.UpdateTitle, 2, null, LocKeys.UpdateButton);
        }

        /// <summary>The panel follows the gate; its button asks the store again (offline: the game runs).</summary>
        public void Bind(ForceUpdateGate gate) => gate.Changed += () =>
        {
            if (gate.Blocked) Show(gate.Check);
            else _dialog.Hide();
        };

        public void Show(System.Action update)
        {
            _dialog.SetLine(0, _ctx.Loc.Get(LocKeys.UpdateLine1));
            _dialog.SetLine(1, _ctx.Loc.Get(LocKeys.UpdateLine2));
            _dialog.Show(update, null);
        }
    }
}
