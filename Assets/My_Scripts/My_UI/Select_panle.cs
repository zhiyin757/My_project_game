using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

public class Select_panle : MonoBehaviour
{
    [SerializeField] private CanvasGroup Targetpanle;
    [SerializeField] private Button Saved1_btn;
    [SerializeField] private Button Saved2_btn;
    [SerializeField] private Button Saved3_btn;
    [SerializeField] private Button Return_btn;

    private CanvasGroup _canvasgroup;

    private void Awake()
    {
        if(_canvasgroup == null)
        {
            _canvasgroup = GetComponent<CanvasGroup>(); 
        }
    
        Return_btn.onClick.AddListener(Returntopanle);
    }

    private void ShowTargetPanle(CanvasGroup tgt)
    {
        tgt.alpha = 1;
        tgt.interactable = true;
        tgt.blocksRaycasts = true;
    }

    private void CloseMe(CanvasGroup tgt)
    {
        tgt.alpha = 0;
        tgt.interactable = false;
        tgt.blocksRaycasts = false;
    }


   private void Returntopanle()
   {
        CloseMe(_canvasgroup);
        ShowTargetPanle(Targetpanle);
   }
}
