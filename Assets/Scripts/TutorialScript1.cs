using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using DG.Tweening;

public class TutorialScript1 : MonoBehaviour
{

    public Image TutorialImage;
    public List<Sprite> TutorialSprites;

    private int index = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void onTutorialPressed()
    {
        index=0;
        onTutorialNextPressed();
    }

    void onTutorialNextPressed()
    {
        if (TutorialImage != null )
        {
            
            if(index >= TutorialSprites.Count)
            {
                index = -1;
                closeTutorial();
                return;
            }
            else
            {
                TutorialImage.sprite = TutorialSprites[index];
                index++;

            }
        }
    }

    void closeTutorial()
    {
        if (TutorialImage != null)
        {
            TutorialImage.gameObject.SetActive(false);
        }
    }

    void turnOnImage()
    {
        if (TutorialImage != null)
        {
            TutorialImage.transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack);
        }
    }

     void turnOffImage()
    {
        if (TutorialImage != null)
        {
            TutorialImage.transform.DOScale(Vector3.zero, 0.5f).SetEase(Ease.OutBack);
        }
    }


}
