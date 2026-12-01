using System;
using DG.Tweening;
using SketchEngine.Mono;
using UnityEngine;

namespace SketchEngine.UIView
{
    public class ViewTransitionEntity : MonoCached
    {
        [Header("Config")]
        [Range(0.1f, 1f)]
        [SerializeField] float _duration = 1f;

        [Range(0f, 1f)]
        [SerializeField] float _insertTime = 0f;

        [SerializeReference, SubclassSelector] ViewTransition[] _transitions = Array.Empty<ViewTransition>();

        public void Apply(View view)
        {
            for (int i = 0; i < _transitions.Length; i++)
            {
                Tween tween = _transitions[i].GetTween(this, _duration);

                if (_insertTime > 0f)
                    view.sequence.Insert(_insertTime, tween);
                else
                    view.sequence.Join(tween);
            }
        }
    }
}
