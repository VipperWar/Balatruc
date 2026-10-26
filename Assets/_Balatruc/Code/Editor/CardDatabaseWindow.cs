using UnityEditor;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Ventana para revisar y editar la base de datos de cartas.
    /// </summary>
    public sealed class CardDatabaseWindow : EditorWindow
    {
        [MenuItem("Balatruc/Base de datos de cartas")]
        private static void Open() => GetWindow<CardDatabaseWindow>().Show();

        // TODO: implementar
    }
}
