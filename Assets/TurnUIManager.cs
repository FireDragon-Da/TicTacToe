using UnityEngine;
using TMPro;
using Unity.Netcode;

public class TurnUIManager : MonoBehaviour
{
    [Header("Assign two TMP_Text objects in Inspector")]
    [SerializeField] private TMP_Text turnText;
    [SerializeField] private TMP_Text resultText;

    void Update()
    {
        if (CircleManager.Instance == null || !NetworkManager.Singleton.IsConnectedClient)
        {
            if (turnText) turnText.text = "";
            if (resultText) resultText.text = "";
            return;
        }

        var cm = CircleManager.Instance;
        int state = cm.GameState; 

        if (state == 0)
        {
            if (turnText)
                turnText.text = cm.IsCurrentPlayerTurn() ? "It's your turn" : "It's not your turn";
            if (resultText)
                resultText.text = "";
        }
        else
        {
            // 胜负/平局
            if (turnText) turnText.text = "";

            if (resultText)
            {
                if (state == 3)
                {
                    resultText.text = "Draw";
                }
                else
                {
                    int myMark = cm.GetCurrentPlayerMark();
                    if (myMark == state)
                        resultText.text = "You won";
                    else
                        resultText.text = "You lost";
                }
            }
        }
    }
}