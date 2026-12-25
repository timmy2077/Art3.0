using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    [RequireComponent(typeof(Button))]
    public sealed class ReforgeFarmGateButton:MonoBehaviour
    {
        private void OnEnable(){GetComponent<Button>().onClick.AddListener(Toggle);}
        private void OnDisable(){GetComponent<Button>().onClick.RemoveListener(Toggle);}
        private void Toggle(){var yard=GetComponentInParent<ReforgeFarmYard>();if(yard!=null)yard.ToggleEntrance();}
    }
}
