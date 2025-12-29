using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System.Collections.Generic;

public class FifteenPuzzle : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private Sprite puzzleImage;

    [Header("Components")]
    [SerializeField] private PlayerControlLock controlLock;

    private const int GridSize = 4;
    private const float TileSize = 160f;

    private VisualElement root;
    private VisualElement puzzleRoot;
    private VisualElement board;
    private VisualElement referenceImage;
    private Button closeButton;
    private List<VisualElement> tiles = new List<VisualElement>();
    private List<int> tileValues = new List<int>();
    private int emptyIndex;
    private bool isGameActive;
    private bool controlLocked;

    public bool IsGameActive => isGameActive;

    public System.Action OnPuzzleSolved;
    public System.Action OnPuzzleClosed;

    public Sprite PuzzleImage
    {
        get => puzzleImage;
        set => puzzleImage = value;
    }

    public void StartGame()
    {
        EnsureUIInitialized();
        if (root == null)
        {
            Debug.LogError("[FifteenPuzzle] UI not initialized (root is null). Check UIDocument/PanelSettings on this object.");
            return;
        }

        root.style.display = DisplayStyle.Flex;
        if (puzzleRoot != null) puzzleRoot.style.display = DisplayStyle.Flex;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        if (controlLock == null)
        {
            controlLock = FindAnyObjectByType<PlayerControlLock>();
            if (controlLock == null)
            {
                var go = new GameObject("PlayerControlLock");
                controlLock = go.AddComponent<PlayerControlLock>();
            }
        }

        controlLock.LockForPuzzle();
        controlLocked = true;

        CreateBoard();
        Shuffle();
        isGameActive = true;
    }

    public void ForceClose()
    {
        if (!isGameActive && (root == null || root.style.display == DisplayStyle.None))
            return;
        CloseGame();
    }

    private void CreateBoard()
    {
        if (board == null) return;

        board.Clear();
        tiles.Clear();
        tileValues.Clear();

        board.style.width = GridSize * TileSize;
        board.style.height = GridSize * TileSize;
        board.style.flexDirection = FlexDirection.Row;
        board.style.flexWrap = Wrap.Wrap;

        int totalTiles = GridSize * GridSize;

        for (int i = 0; i < totalTiles; i++)
        {
            int row = i / GridSize;
            int col = i % GridSize;

            var tile = CreateTile(i, row, col, i == totalTiles - 1);
            tiles.Add(tile);
            board.Add(tile);
        }

        SetupReferenceImage();
    }

    private VisualElement CreateTile(int index, int row, int col, bool isEmpty)
    {
        var tile = new VisualElement();
        tile.style.width = TileSize;
        tile.style.height = TileSize;
        tile.style.borderLeftWidth = tile.style.borderTopWidth = 
        tile.style.borderRightWidth = tile.style.borderBottomWidth = 1;
        tile.style.borderLeftColor = tile.style.borderTopColor = 
        tile.style.borderRightColor = tile.style.borderBottomColor = Color.black;
        tile.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);

        if (isEmpty)
        {
            tile.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
            emptyIndex = index;
            tileValues.Add(-1);
        }
        else
        {
            var sprite = CreateSpriteSlice(puzzleImage, row, col);
            tile.style.backgroundImage = new StyleBackground(sprite);
            tileValues.Add(index);
        }

        int tileIndex = index;
        tile.AddManipulator(new Clickable(() => OnTileClicked(tileIndex)));

        return tile;
    }

    private void SetupReferenceImage()
    {
        if (referenceImage == null || puzzleImage == null) return;

        referenceImage.style.backgroundImage = new StyleBackground(puzzleImage);
        referenceImage.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
        referenceImage.style.width = GridSize * TileSize * 0.9f;
        referenceImage.style.height = GridSize * TileSize * 0.9f;
    }

    private void EnsureUIInitialized()
    {
        if (root != null) return;

        var uiDoc = GetComponent<UIDocument>();
        if (uiDoc == null)
        {
            Debug.LogError("[FifteenPuzzle] UIDocument not found on object. Please add UIDocument with PanelSettings/UXML.");
            return;
        }

        root = uiDoc.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("[FifteenPuzzle] rootVisualElement is null. Check PanelSettings and UXML assignment.");
            return;
        }

        puzzleRoot = root.Q<VisualElement>("puzzle-root");
        board = root.Q<VisualElement>("board");
        referenceImage = root.Q<VisualElement>("reference-image");
        closeButton = root.Q<Button>("close-button");
        root.style.display = DisplayStyle.None;
        if (puzzleRoot != null) puzzleRoot.style.display = DisplayStyle.None;

        if (closeButton != null)
            closeButton.clicked += CloseGame;
    }

    private Sprite CreateSpriteSlice(Sprite original, int row, int col)
    {
        if (original == null || original.texture == null) return null;

        var tex = original.texture;
        int partWidth = tex.width / GridSize;
        int partHeight = tex.height / GridSize;
        int x = col * partWidth;
        int y = (GridSize - 1 - row) * partHeight;

        return Sprite.Create(tex, new Rect(x, y, partWidth, partHeight), 
            new Vector2(0.5f, 0.5f), original.pixelsPerUnit);
    }

    private void Shuffle()
    {
        var rng = new System.Random();
        int moves = GridSize * 2;
        int prevEmpty = -1;

        for (int i = 0; i < moves; i++)
        {
            var neighbours = GetNeighbourIndices(emptyIndex);
            if (prevEmpty != -1 && neighbours.Count > 1)
                neighbours.Remove(prevEmpty);

            int next = neighbours[rng.Next(neighbours.Count)];
            prevEmpty = emptyIndex;
            SwapTiles(emptyIndex, next);
            emptyIndex = next;
        }

        MoveEmptyToLast();
    }

    private void MoveEmptyToLast()
    {
        int last = GridSize * GridSize - 1;
        int lastRow = last / GridSize;
        int lastCol = last % GridSize;
        int safety = GridSize * GridSize * 10;

        while (emptyIndex != last && safety-- > 0)
        {
            var neighbours = GetNeighbourIndices(emptyIndex);
            int best = neighbours[0];
            int bestDist = int.MaxValue;

            foreach (var n in neighbours)
            {
                int nr = n / GridSize;
                int nc = n % GridSize;
                int dist = Mathf.Abs(lastRow - nr) + Mathf.Abs(lastCol - nc);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = n;
                }
            }

            SwapTiles(emptyIndex, best);
            emptyIndex = best;
        }
    }

    private List<int> GetNeighbourIndices(int index)
    {
        var neighbours = new List<int>();
        int row = index / GridSize;
        int col = index % GridSize;

        if (row > 0) neighbours.Add(index - GridSize);
        if (row < GridSize - 1) neighbours.Add(index + GridSize);
        if (col > 0) neighbours.Add(index - 1);
        if (col < GridSize - 1) neighbours.Add(index + 1);

        return neighbours;
    }

    private void OnTileClicked(int clickedIndex)
    {
        if (!isGameActive) return;
        if (isAnimating) return;

        if (IsNeighbour(clickedIndex, emptyIndex))
        {
            StartCoroutine(AnimateMove(clickedIndex, emptyIndex));
        }
    }

    private void CloseGame()
    {
        isGameActive = false;
        if (root != null)
            root.style.display = DisplayStyle.None;
        if (puzzleRoot != null) puzzleRoot.style.display = DisplayStyle.None;
        InteractionDetector.ClearHint();
        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;

        if (controlLocked && controlLock != null)
        {
            controlLock.UnlockAfterPuzzle();
            controlLocked = false;
        }

        OnPuzzleClosed?.Invoke();
    }

    private bool IsNeighbour(int a, int b)
    {
        int rowA = a / GridSize, colA = a % GridSize;
        int rowB = b / GridSize, colB = b % GridSize;

        return (Mathf.Abs(rowA - rowB) == 1 && colA == colB) ||
               (Mathf.Abs(colA - colB) == 1 && rowA == rowB);
    }

    private void SwapTiles(int a, int b)
    {
        var tempBg = tiles[a].style.backgroundImage;
        tiles[a].style.backgroundImage = tiles[b].style.backgroundImage;
        tiles[b].style.backgroundImage = tempBg;

        int tempValue = tileValues[a];
        tileValues[a] = tileValues[b];
        tileValues[b] = tempValue;
    }

    private bool CheckWin()
    {
        int total = GridSize * GridSize;
        for (int i = 0; i < total; i++)
        {
            int expected = (i == total - 1) ? -1 : i;
            if (tileValues[i] != expected) return false;
        }
        return true;
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.clicked -= CloseGame;

        // На всякий случай возвращаем управление, если объект уничтожается
        if (controlLocked && controlLock != null)
        {
            controlLock.UnlockAfterPuzzle();
            controlLocked = false;
        }
    }

    // --- Animation helpers ---

    private bool isAnimating;

    private IEnumerator AnimateMove(int fromIdx, int toIdx)
    {
        isAnimating = true;

        var from = tiles[fromIdx];
        var to = tiles[toIdx];

        var fromBounds = from.worldBound;
        var toBounds = to.worldBound;

        var ghost = CreateGhost(from.style.backgroundImage, fromBounds);
        root.Add(ghost);

        // Скрываем исходную плитку на время анимации
        var originalBgFrom = from.style.backgroundImage;
        from.style.backgroundImage = new StyleBackground();

        float duration = 0.15f;
        float t = 0f;
        var start = root.WorldToLocal(new Vector2(fromBounds.xMin, fromBounds.yMin));
        var end = root.WorldToLocal(new Vector2(toBounds.xMin, toBounds.yMin));

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            var pos = Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            ghost.style.left = pos.x;
            ghost.style.top = pos.y;
            yield return null;
        }

        // Завершаем перемещение и возвращаем фон
        from.style.backgroundImage = originalBgFrom;
        SwapTiles(fromIdx, toIdx);
        emptyIndex = fromIdx;

        ghost.RemoveFromHierarchy();

        bool win = CheckWin();
        if (win)
        {
            isGameActive = false;
            OnPuzzleSolved?.Invoke();
            yield return AnimateCompletion();
            CloseGame();
        }

        isAnimating = false;
    }

    private VisualElement CreateGhost(StyleBackground bg, Rect worldRect)
    {
        var ghost = new VisualElement();
        ghost.style.position = Position.Absolute;
        ghost.style.backgroundImage = bg;
        ghost.style.width = worldRect.width;
        ghost.style.height = worldRect.height;
        var local = root.WorldToLocal(new Vector2(worldRect.xMin, worldRect.yMin));
        ghost.style.left = local.x;
        ghost.style.top = local.y;
        ghost.pickingMode = PickingMode.Ignore;
        return ghost;
    }

    private IEnumerator AnimateCompletion()
    {
        // Находим пустую ячейку (в собранном пазле она последняя)
        int lastIdx = GridSize * GridSize - 1;
        var emptyTile = tiles[lastIdx];
        var bounds = emptyTile.worldBound;

        // Создаем спрайт для недостающего кусочка
        var missingSprite = CreateSpriteSlice(puzzleImage, GridSize - 1, GridSize - 1);
        var bg = new StyleBackground(missingSprite);

        // Создаем фантом на месте пустой ячейки
        var ghost = CreateGhost(bg, bounds);
        
        // Начальное состояние: масштаб большой ("близко к экрану"), прозрачность 0
        float startScale = 3f;
        ghost.style.scale = new Scale(new Vector2(startScale, startScale));
        ghost.style.opacity = 0f;
        root.Add(ghost);

        float duration = 0.6f;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float p = Mathf.SmoothStep(0f, 1f, t);
            
            // Уменьшаем масштаб от startScale до 1
            float s = Mathf.Lerp(startScale, 1f, p);
            ghost.style.scale = new Scale(new Vector2(s, s));
            
            // Быстро проявляем прозрачность
            ghost.style.opacity = Mathf.Lerp(0f, 1f, t * 3f);
            
            yield return null;
        }

        ghost.style.scale = new Scale(Vector2.one);
        ghost.style.opacity = 1f;
        
        emptyTile.style.backgroundImage = bg;
        emptyTile.style.backgroundColor = new StyleColor(Color.white);
        ghost.RemoveFromHierarchy();

        // Пауза перед закрытием
        yield return new WaitForSeconds(0.8f);
    }
}
