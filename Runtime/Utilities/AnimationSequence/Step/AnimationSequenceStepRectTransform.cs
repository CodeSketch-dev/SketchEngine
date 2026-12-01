using UnityEngine;

namespace SketchEngine.Utilities.Animations
{
    public abstract class AnimationSequenceStepRectTransform : AnimationSequenceStepAction<RectTransform>
    {
        [SerializeField]
        protected Vector3 _value;

        [SerializeField]
        protected Vector3 _valueStart;

        [SerializeField]
        protected bool _snapping = false;
    }
}