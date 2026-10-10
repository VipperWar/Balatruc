#if ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif
using UnityEditor;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Ventana para revisar y editar la base de datos de cartas.
    /// </summary>
#if ODIN_INSPECTOR
    public sealed class CardDatabaseWindow : OdinEditorWindow
#else
    // TODO: quitar el fallback cuando Odin esté importado.
    public sealed class CardDatabaseWindow : EditorWindow
#endif
    {
        [MenuItem("Balatruc/Base de datos de cartas")]
        private static void Open() => GetWindow<CardDatabaseWindow>().Show();

        // TODO: implementar
    }
}
