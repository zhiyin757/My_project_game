using UnityEngine;
using UnityEngine.UI;

public class Start_panle : MonoBehaviour
{
    [SerializeField] private CanvasGroup TargetPanle;
  
    [SerializeField] private Button startbtn;
    [SerializeField] private Button quitbtn;
    private CanvasGroup _canvasgroup;

    private void Awake()
    {
        quitbtn.onClick.AddListener(quitgame);
        startbtn.onClick.AddListener(startgame);
    }
    private void Start()
    {
        if (_canvasgroup == null)
        {
            _canvasgroup = GetComponent<CanvasGroup>();
        }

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

    private void startgame()
    {
        ShowTargetPanle(TargetPanle);
        CloseMe(_canvasgroup);
    }
    private void quitgame()
    {
        Application.Quit();

    }

       
}
