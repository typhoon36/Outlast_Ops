using System.Collections.Generic;


public interface IInteractOptions
{
    IReadOnlyList<InteractOptionData> GetInteractOptions(UnityEngine.GameObject interactor);
}


public readonly struct InteractOptionData
{
    public readonly string Label;
    public readonly System.Action<UnityEngine.GameObject> Execute;

    public InteractOptionData(string label, System.Action<UnityEngine.GameObject> execute)
    {
        Label = label;
        Execute = execute;
    }

   
    public InteractOptionData(IInteractionCommand command)
    {
        Label = command.Label;
        Execute = interactor =>
        {
            if (command.CanExecute(interactor))
                command.Execute(interactor);
        };
    }
}
