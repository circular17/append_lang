using Append.Types;
using Append.Web;

namespace Append.AST
{
    /// <summary>
    /// Body of the functions "answer serve port" and "start serve answer; port". The function is called for each request, 
    /// one after the other. If it is stopped by an exception, only this request fails and the state stays as it was.
    /// </summary>
    internal class ASTServe(ASTNode[] parameters, Func<WebRequest, Value> makeRequest, OutcomeTypeDef result, TypeId resultType) : ASTNode
    {
        /// <summary>
        /// What is kept in the evaluation stack while the function is called
        /// </summary>
        private class Progress(WebServer server, FunctionValue function, Value state)
        {
            public WebServer Server { get; } = server;
            public FunctionValue Function { get; } = function;
            public Value State { get; set; } = state;
            public WebRequest? Request { get; set; }
        }

        private const int Wait = 4;
        private const int Answered = 5;
        private const int Failed = 6;
        private const int WaitingTime = 100;

        private bool HasState => parameters.Length == 3;
        public TypeId ResultType => resultType;

        internal override int SubNodeCount => parameters.Length;
        internal override ASTNode GetSubNode(int index) => parameters[index];
        internal override void SetSubNode(int index, ASTNode node) => parameters[index] = node;

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            if (step < parameters.Length)
            {
                if (step > 0)
                    context.PushValue();
                return (ASTSignal.Enter, parameters[step++]);
            }
            switch (step)
            {
                default:
                    var number = context.Value;
                    context.PopValue();
                    var answer = FunctionValue.Of(context.Value);
                    var start = Value.Void;
                    if (HasState)
                    {
                        context.PopValue();
                        start = context.Value.Share();
                    }
                    var server = WebFunctions.Open(number, out var error);
                    if (server == null)
                    {
                        context.Value = Value.FromObject(new TagValue(result.Missing, Value.FromString(error)), resultType);
                        return (ASTSignal.Done, null);
                    }
                    context.Own(server);
                    context.Value = new Value(TypeId.Void, default, new Progress(server, answer, start));
                    step = Wait;
                    return (ASTSignal.Continue, null);

                case Wait:
                    var progress = (Progress)context.Value.Object!;
                    if (progress.Server.IsStopped)
                    {
                        context.DisposeOwned(progress.Server);
                        context.Value = Value.FromObject(new TagValue(result.Ok, Value.Void), resultType);
                        return (ASTSignal.Done, null);
                    }
                    // the program can be interrupted between two steps
                    progress.Request = progress.Server.Take(WaitingTime);
                    if (progress.Request == null)
                        return (ASTSignal.Continue, null);
                    context.PushValue();
                    context.PushUnwind(this, exceptionStep: Failed);
                    if (HasState)
                    {
                        context.Value = progress.State;
                        context.PushValue();
                    }
                    context.Value = makeRequest(progress.Request);
                    context.PushValue();
                    context.EnterFunctionValue(this, progress.Function, step = Answered);
                    return (ASTSignal.Enter, progress.Function.Function);

                case Answered:
                    context.ExitFunctionValue(this);
                    context.PopUnwind(this);
                    var returned = context.Value;
                    context.PopValue();
                    progress = (Progress)context.Value.Object!;
                    var answered = progress.Request!;
                    try
                    {
                        var items = HasState ? ((TupleValue)returned.Object!).Items : [returned];
                        WebServer.Answer(answered, WebFunctions.ReadResponse(items[0]));
                        if (HasState)
                            progress.State = items[1].Share();
                    }
                    catch (RunException e)
                    {
                        Fail(answered, e.Message);
                    }
                    step = Wait;
                    return (ASTSignal.Continue, null);

                case Failed:
                    var message = StringTypeDef.GetValue(context.Value);
                    context.PopUnwind(this);
                    context.PopValue();
                    Fail(((Progress)context.Value.Object!).Request!, message);
                    step = Wait;
                    return (ASTSignal.Continue, null);
            }
        }

        /// <summary>
        /// The details are only for the author of the program
        /// </summary>
        private static void Fail(WebRequest request, string message)
        {
            WebServer.Log($"{request.Description}: {message}");
            WebServer.Answer(request, new WebResponse(500, "text/plain", "The server could not answer."));
        }

        internal override string ToString(int surroundingPriority)
            => Parsing.Operations.CallToString(WebFunctions.Serve, parameters, surroundingPriority);
    }
}
