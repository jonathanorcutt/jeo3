using Microsoft.AspNetCore.Components;

namespace JEO3.Diagrams
{
    public class TableNodeBase<TNode> : ComponentBase where TNode : BaseNodeModel
    {
        [Parameter]
        public TNode Node { get; set; } = default!;

        [Parameter]
        public EventCallback<TNode> OnNodeSelected { get; set; }

        protected async Task HandleSelection()
        {
            if (Node is not null)
            {
                await OnNodeSelected.InvokeAsync(Node);
            }
        }
    }
}