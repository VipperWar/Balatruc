using System.Collections.Generic;
using Balatruc.Deck;
using Balatruc.Presentation.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Va en el jugador. Sabe qué Interactable tiene cerca, muestra el aviso («[E] Bajar al siguiente piso»)
    /// y lo activa al pulsar Interact. El texto del aviso es un LocalizedString de la tabla UI: se resuelve al
    /// cambiar de objetivo y se actualiza solo si cambia el idioma. También bloquea el movimiento durante diálogos.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Player/Interact de InputSystem_Actions (E). Basta con pulsar: se ignora el Hold de la acción.")]
        [SerializeField] private InputActionReference interactAction;

        private readonly List<Interactable> inRange = new List<Interactable>();
        private InteractionPromptView promptView;
        private string keyLabel = "E";

        private LocalizedString activePrompt; // el que está suscrito ahora mismo
        private string promptText;            // su valor en el idioma actual (null mientras carga)
        private int lockCount;

        public Interactable Focus { get; private set; }
        public bool ControlsLocked { get; private set; }

        private void Awake()
        {
            promptView = InteractionPromptView.Create();
            if (interactAction != null)
            {
                string label = interactAction.action.GetBindingDisplayString(
                    InputBinding.MaskByGroup("Keyboard&Mouse"), InputBinding.DisplayStringOptions.DontIncludeInteractions);
                if (!string.IsNullOrEmpty(label)) keyLabel = label;
            }
        }

        private void OnEnable() => interactAction?.action.Enable();

        private void OnDisable()
        {
            interactAction?.action.Disable();
            SetPrompt(null);
        }

        private void OnDestroy()
        {
            if (promptView != null) Destroy(promptView.gameObject);
        }

        internal void EnterRange(Interactable target)
        {
            if (!inRange.Contains(target)) inRange.Add(target);
        }

        internal void ExitRange(Interactable target) => inRange.Remove(target);

        /// <summary>
        /// Bloquea (true) o libera (false) el movimiento y la interacción. Lleva la cuenta: si un diálogo y un cambio
        /// de piso bloquean a la vez, el jugador no se suelta hasta que los dos liberan.
        /// </summary>
        public void LockControls(bool locked)
        {
            lockCount = Mathf.Max(0, lockCount + (locked ? 1 : -1));
            ControlsLocked = lockCount > 0;
            // No se desactiva el controlador: si no, el Animator se queda congelado y corta la animación.
            var movement = GetComponent<ChibiController>();
            if (movement != null) movement.InputLocked = ControlsLocked;
        }

        private void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;

            // Al cambiar de sala, la anterior se desactiva sin avisar (OnTriggerExit no llega).
            inRange.RemoveAll(i => i == null || !i.isActiveAndEnabled);

            Focus = null;
            float best = float.MaxValue;
            foreach (var candidate in inRange)
            {
                if (!candidate.CanInteract) continue;
                float distance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distance < best) { best = distance; Focus = candidate; }
            }

            bool canAct = Focus != null && !ControlsLocked && !ConfirmDialog.IsOpen && !ConfirmDialog.ClosedThisFrame &&
                          !Balatruc.Dialogue.DialogueView.IsOpen && !Balatruc.Dialogue.DialogueView.ClosedThisFrame &&
                          !Balatruc.Dialogue.DialogueShowcaseOverlay.IsOpen;
            SetPrompt(canAct ? Focus.Prompt : null);

            if (canAct && !string.IsNullOrEmpty(promptText)) promptView.Show(keyLabel, promptText);
            else promptView.Hide();

            if (canAct && interactAction != null && interactAction.action.WasPressedThisFrame())
                Focus.Interact(this);
        }

        // Cambia el texto suscrito. StringChanged se dispara al suscribirse (si la tabla ya está cargada),
        // cuando termina de cargar y cada vez que cambia el idioma.
        private void SetPrompt(LocalizedString prompt)
        {
            if (ReferenceEquals(prompt, activePrompt)) return;

            if (activePrompt != null) activePrompt.StringChanged -= OnPromptChanged;
            activePrompt = prompt;
            promptText = null;
            if (activePrompt != null && !activePrompt.IsEmpty) activePrompt.StringChanged += OnPromptChanged;
        }

        private void OnPromptChanged(string value) => promptText = value;

        /// <summary>Lo usan las herramientas de editor al montar el prefab del jugador.</summary>
        public void SetUp(InputActionReference interact) => interactAction = interact;
    }
}
