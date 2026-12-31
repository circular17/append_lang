using Append.Types;
using Append.Web;

namespace Append.AST
{
    /// <summary>
    /// Body of the function "answer serve port". The function is called for each request, one after the other. 
    /// If it is stopped by an exception, only this request fails.
    /// </summary>
    internal class ASTServe(ASTNode function, ASTNode port, Func<WebRequest, Value> makeRequest, OutcomeTypeDef result, TypeId resultType) : ASTNode
    {
        /// <summary>
        /// What is kept in the evaluation stack while the function is called
        /// </summary>
        private class Progress(WebServer server, FunctionValue function)
        {
            public WebServer Server { get; } = server;
            public FunctionValue Function { get; } = function;
            public WebRequest? Request { get; set; }
        }

        private const int Open = 2;
        private const int Wait = 3;
        private const int Answered = 4;
        private const int Failed = 5;
        private const int WaitingTime = 100;

        public TypeId ResultType => resultType;

        internal override int SubNodeCount => 2;
        internal override ASTNode GetSubNode(int index) => index == 0 ? function : port;
        internal override void SetSubNode(int index, ASTNode node)
        {
            if (index == 0)
                function = node;
            else
                port = node;
        }

        internal override (ASTSignal, ASTNode?) Step(VMThread context, ref int step)
        {
            switch (step)
            {
                case 0:
                    step++;
                    return (ASTSignal.Enter, function);

                case 1:
                    context.PushValue();
                    step = Open;
                    return (ASTSignal.Enter, port);

                case Open:
                    var number = context.Value;
                    context.PopValue();
                    var answer = FunctionValue.Of(context.Value);
                    var server = WebFunctions.Open(number, out var error);
                    if (server == null)
                    {
                        context.Value = Value.FromObject(new TagValue(result.Missing, Value.FromString(error)), resultType);
                        return (ASTSignal.Done, null);
                    }
                    context.Own(server);
                    context.Value = new Value(TypeId.Void, default, new Progress(server, answer));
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
                    context.Value = makeRequest(progress.Request);
                    context.PushValue();
                    context.EnterFunctionValue(this, progress.Function, step = Answered);
                    return (ASTSignal.Enter, progress.Function.Function);

                case Answered:
                    context.ExitFunctionValue(this);
                    context.PopUnwind(this);
                    var response = context.Value;
                    context.PopValue();
                    var answered = ((Progress)context.Value.Object!).Request!;
                    try
                    {
                        WebServer.Answer(answered, WebFunctions.ReadResponse(response));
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

                default:
                    throw new Exceptions.InvalidStepException();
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
            => Parsing.Operations.CallToString(WebFunctions.Serve, [function, port], surroundingPriority);
    }
}
