using UnityEngine;

namespace Tofu
{
    /// <summary>
    /// 挂在木勺上：对着桶里的豆堆按左键，从最上面一层开始舀。
    /// 层数由你在 Inspector 里手动列，元素 0 = 最下面一层。
    /// </summary>
    public class BeanScoop : MonoBehaviour
    {
        [Tooltip("桶里的豆子层：元素 0 = 最下面一层，往上依次填。不想算的物体（水、桶盖）不要放进来")]
        public Transform[] layers = new Transform[0];

        [Tooltip("勺子上的那堆豆子（木勺的子物体，默认是关着的）")]
        public GameObject beansOnLadle;

        [Tooltip("舀几次算满（1 = 一舀就满）")]
        public int scoopsToFill = 1;

        [Tooltip("触发“减一层”时，桶里一次减少几层")]
        public int layersPerScoop = 1;

        [Tooltip("累计舀几次，桶里才减少一层（和“勺子几次装满”是两件事）")]
        public int scoopsPerLayer = 2;

        int scooped;
        int sinceLayer;

        public bool HasBeans { get { return scooped >= scoopsToFill; } }

        public int LayersLeft
        {
            get
            {
                int n = 0;
                for (int i = 0; i < layers.Length; i++)
                    if (layers[i] != null && layers[i].gameObject.activeSelf) n++;
                return n;
            }
        }
        
                /// <summary>桶里的豆子一共能舀几勺 = 层数 × 每层几勺</summary>
        public int TotalScoops
        {
            get { return layers.Length * Mathf.Max(1, scoopsPerLayer); }
        }

        void Awake()
        {
            if (beansOnLadle != null) beansOnLadle.SetActive(false);
        }

        public bool Scoop()
        {
            if (LayersLeft == 0) return false;
            if (HasBeans) return false;

            scooped++;
            if (scooped >= scoopsToFill && beansOnLadle != null)
                beansOnLadle.SetActive(true);

            sinceLayer++;
            if (sinceLayer >= scoopsPerLayer)
            {
                sinceLayer = 0;

                int removed = 0;
                for (int i = layers.Length - 1; i >= 0 && removed < layersPerScoop; i--)
                {
                    if (layers[i] == null) continue;
                    if (!layers[i].gameObject.activeSelf) continue;

                    layers[i].gameObject.SetActive(false);
                    removed++;
                }
            }

            return true;
        }

        public void Clear()
        {
            scooped = 0;
            if (beansOnLadle != null) beansOnLadle.SetActive(false);
        }

        public void SetPileRoot(Transform root)
        {
            if (root == null) return;

            int n = Mathf.Min(layers.Length, root.childCount);
            for (int i = 0; i < n; i++) layers[i] = root.GetChild(i);
            for (int i = n; i < layers.Length; i++) layers[i] = null;

            scooped = 0;
            sinceLayer = 0;
            if (beansOnLadle != null) beansOnLadle.SetActive(false);
        }
    }
}