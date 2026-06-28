using System;

public enum UpdateType
{
    None = 0, 
    Manual = 1, 
    Update = 2
}

public enum LayoutFitType
{
    None = 0,
    FitToChildren = 1, 
    FitToParent = 2,
}

public enum LayoutDirectionType
{
    None = 0,
    Horizontal = 1,
    Vertical = 2,
}

public enum AlignmentAnchorType
{
    None = 0,
    TopLeft = 1,
    TopCenter = 2,
    TopRight = 3,
    MiddleLeft = 4,
    MiddleCenter = 5,
    MiddleRight = 6,
    BottomLeft = 7,
    BottomCenter = 8,
    BottomRight = 9,
}

[Serializable]
public struct MarginData
{
    public float top;
    public float bottom;
    public float left;
    public float right;
}
