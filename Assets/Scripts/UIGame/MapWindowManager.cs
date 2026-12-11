using UnityEngine;

namespace BlockeonsDratris.UI
{
    /// <summary>
    /// Garante que só uma janela da cena de mapa esteja aberta por vez.
    /// Quando uma janela está aberta, qualquer outra é rejeitada.
    /// </summary>
    public static class MapWindowManager
    {
        private static GameObject current;

        /// <summary>True se existe alguma janela aberta (e ainda ativa).</summary>
        public static bool IsAnyOpen
        {
            get
            {
                if (current != null && !current.activeInHierarchy) current = null;
                return current != null;
            }
        }

        /// <summary>Tenta abrir a janela. Retorna false se outra já estiver aberta.</summary>
        public static bool TryOpen(GameObject window)
        {
            if (window == null) return false;
            if (IsAnyOpen && current != window) return false;

            current = window;
            window.SetActive(true);
            return true;
        }

        /// <summary>Fecha a janela e libera o slot.</summary>
        public static void Close(GameObject window)
        {
            if (window == null) return;
            window.SetActive(false);
            if (current == window) current = null;
        }

        /// <summary>Chamar ao carregar a cena do mapa (limpa referência antiga).</summary>
        public static void Reset()
        {
            current = null;
        }
    }
}