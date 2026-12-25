using Append.Types;

namespace Append.AST
{
    /// <summary>
    /// Node having its own frame, where parameters come first, followed by local variables
    /// </summary>
    public abstract class ASTVarContainer : ASTNode
    {
        private readonly List<Variable> _variables = [];

        /// <summary>
        /// Nesting level: 0 for the main program, 1 for its functions, etc.
        /// </summary>
        public int Depth { get; internal set; }

        /// <summary>
        /// Function or program where this one is defined
        /// </summary>
        internal ASTVarContainer? Parent { get; set; }

        /// <summary>
        /// Variables of enclosing functions that are used here
        /// </summary>
        internal HashSet<Variable> OuterVariables { get; } = [];

        /// <summary>
        /// Variables of enclosing functions that are modified here, with the position in the source code
        /// </summary>
        internal List<(Variable Variable, int Position)> OuterChanges { get; } = [];

        /// <summary>
        /// Functions that are called here or used as values
        /// </summary>
        internal HashSet<ASTFunction> UsedFunctions { get; } = [];

        public int ParameterCount { get; private set; }

        public IReadOnlyList<Variable> Variables => _variables;

        protected void AddParameter(Parameter parameter)
        {
            _variables.Add(new Variable(parameter.Name, parameter.TypeName, this, _variables.Count) 
                { Kind = VariableKind.Parameter, Pattern = parameter.Pattern });
            ParameterCount++;
        }

        /// <summary>
        /// Adds a variable. Different blocks may each have a variable with the same name.
        /// </summary>
        internal Variable AddLocalVariable(string name, string typeName, TypeId typeId)
        {
            var variable = new Variable(name, typeName, this, _variables.Count) { TypeId = typeId };
            _variables.Add(variable);
            return variable;
        }
    }
}
