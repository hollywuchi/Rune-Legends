using System;
using BehaviorTree.Core;
using UnityEngine;

public class BehaviorTreeRunner : MonoBehaviour
{
    public bool isInto = true;
    public BehaviorTreeSO treeAssets;
    [HideInInspector] public BehaviorTreeSO _runtimeTree;
    
    private void Start()
    {
        if (treeAssets == null) return;
        var context = EnemyContext.CreateFromObject(gameObject);
        _runtimeTree = treeAssets.Clone();
        _runtimeTree.Bind(context);
    }

    private void Update()
    {
        if (isInto && _runtimeTree != null)
            _runtimeTree.UpdateTree();
    }

    /// <summary>
    /// 重置行为树实例及黑板状态
    /// </summary>
    public void ResetTree(bool activeAfterReset = false)
    {
        isInto = activeAfterReset;

        if (_runtimeTree != null)
        {
            _runtimeTree.rootNode?.Abort();

            if (_runtimeTree.allNodes != null)
            {
                foreach (var node in _runtimeTree.allNodes)
                {
                    if (node != null)
                        Destroy(node);
                }
            }

            Destroy(_runtimeTree);
            _runtimeTree = null;
        }

        if (treeAssets == null) return;

        var context = EnemyContext.CreateFromObject(gameObject);
        _runtimeTree = treeAssets.Clone();
        _runtimeTree.Bind(context);
    }

    public void DestroySelf() => Destroy(gameObject);
}