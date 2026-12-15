using System;

namespace Balatruc.Core.Dialogue
{
    /// <summary>
    /// Contexto de juego que consulta DialogueSession para evaluar condiciones y aplicar consecuencias
    /// sin acoplar Core a Unity ni a RunManager.
    /// </summary>
    public interface IDialogueContext
    {
        int Chickpeas { get; }
        int Keys { get; }
        bool HasCompanion { get; }
        bool HasFlag(string key);

        /// <summary>
        /// Aplica un efecto de diálogo. Si el efecto requiere interacción asíncrona (ej. ConfirmDialog
        /// de cambio de acompañante), llama a <paramref name="onCompleted"/> al terminar.
        /// </summary>
        void ApplyEffect(DialogueEffect effect, Action<DialogueEffectResult> onCompleted);
    }

    /// <summary>Contexto en memoria para tests unitarios y modo previsualización sin RunManager.</summary>
    public sealed class MemoryDialogueContext : IDialogueContext
    {
        private readonly System.Collections.Generic.HashSet<string> flags =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        public int Chickpeas { get; set; }
        public int Keys { get; set; }
        public bool HasCompanion { get; set; }
        public bool DuelRequested { get; private set; }
        public bool ShopRequested { get; private set; }
        public string LastLootRequested { get; private set; } = "";

        public MemoryDialogueContext(int chickpeas = 20, int keys = 0, bool hasCompanion = false)
        {
            Chickpeas = chickpeas;
            Keys = keys;
            HasCompanion = hasCompanion;
        }

        public bool HasFlag(string key) => !string.IsNullOrEmpty(key) && flags.Contains(key);

        public void SetFlag(string key)
        {
            if (!string.IsNullOrEmpty(key)) flags.Add(key);
        }

        public void ApplyEffect(DialogueEffect effect, Action<DialogueEffectResult> onCompleted)
        {
            switch (effect.kind)
            {
                case DialogueEffectKind.GiveChickpeas:
                    Chickpeas = Math.Max(0, Chickpeas + effect.intValue);
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, $"+{effect.intValue} garbanzos"));
                    return;

                case DialogueEffectKind.SpendChickpeas:
                    if (Chickpeas < effect.intValue)
                    {
                        onCompleted?.Invoke(new DialogueEffectResult(false, effect.kind, ""));
                        return;
                    }
                    Chickpeas -= effect.intValue;
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, $"-{effect.intValue} garbanzos"));
                    return;

                case DialogueEffectKind.GiveKeys:
                    Keys = Math.Max(0, Keys + effect.intValue);
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, $"+{effect.intValue} llave"));
                    return;

                case DialogueEffectKind.OfferPoolLoot:
                case DialogueEffectKind.OfferSpecificLoot:
                    LastLootRequested = effect.stringValue ?? "";
                    HasCompanion = true;
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind,
                        string.IsNullOrEmpty(effect.stringValue) ? "Recompensa recibida" : effect.stringValue));
                    return;

                case DialogueEffectKind.StartDuel:
                    DuelRequested = true;
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, "Empieza el duelo"));
                    return;

                case DialogueEffectKind.OpenShop:
                    ShopRequested = true;
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, "Tienda abierta"));
                    return;

                case DialogueEffectKind.RevealSecretHint:
                    SetFlag("secret_hint");
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, "Pista secreta desbloqueada"));
                    return;

                case DialogueEffectKind.SetFlag:
                    SetFlag(effect.stringValue);
                    onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, ""));
                    return;

                default:
                    onCompleted?.Invoke(DialogueEffectResult.Empty);
                    return;
            }
        }
    }
}
