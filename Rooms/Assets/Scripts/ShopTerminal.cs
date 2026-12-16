using UnityEngine;

// ======================================================================
// ShopTerminal — the computer in the lobby.
// ======================================================================
public class ShopTerminal : Interactable
{
    public override string Prompt(PlayerController p) => "Use shop terminal  [E]";
    public override void Interact(PlayerController p) => Hud.I.OpenShop();
}
