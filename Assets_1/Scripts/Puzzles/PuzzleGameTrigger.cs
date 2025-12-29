using UnityEngine;
using UnityEngine.UIElements;

public class PuzzleGameTrigger : MonoBehaviour, IInteractable
{
    [SerializeField] private FifteenPuzzle puzzle;
    [SerializeField] private Sprite puzzleImage;

    private void Start()
    {
        if (puzzle == null)
        {
            puzzle = UnityEngine.Object.FindAnyObjectByType<FifteenPuzzle>();
        }

        if (puzzle == null)
        {
            Debug.LogError($"[PuzzleGameTrigger] {gameObject.name}: FifteenPuzzle не назначен!");
        }
    }

    public void Interact()
    {
        if (puzzle == null) return;

        if (puzzleImage != null)
        {
            puzzle.PuzzleImage = puzzleImage;
        }

        InteractionDetector.ClearHint();
        puzzle.StartGame();
    }

    public string GetInteractText()
    {
        return "Собрать картинку";
    }
}
