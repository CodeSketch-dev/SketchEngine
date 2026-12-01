using System;
using UnityEngine;

namespace SketchEngine.Audio
{
    [Serializable]
    public enum AudioMode
    {
        [InspectorName("2D")]
        Mode2D,
        [InspectorName("3D")]
        Mode3D
    }
}
