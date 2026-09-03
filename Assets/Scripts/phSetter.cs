using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;
public class phSetter : MonoBehaviour
{
    
    [SerializeField]
    List <Image> numbers;

    public static phSetter instance;

    public int setted=-1;

    void Awake()
    {
        instance = this;
    }
    void Start()
    {
        resetPhAll();
    }


    public void setPH(float ph, float time = 0.5f)
    {
        int phInt = (int)Mathf.Round(ph);
        if(phInt > 0 && phInt < 15){
            setted = phInt-1;
          numbers[phInt-1].DOFade(1, time);
          }
    }

    public void resetPhAll()
    {
        foreach (var item in numbers)
        {
            Color color = item.color;
            color.a = 0;
            item.color = color;
        }
    }

    public void resetPH(float duration = 0f)
    {
        if (setted == -1) return;
        if (duration == 0f)
        {
            Color color = numbers[setted].color;
            color.a = 0;
            numbers[setted].color = color;
            setted = -1;
            return;
        }
        else
        {
            numbers[setted].DOFade(0, duration);
        setted = -1;
    }







}

}
