using gex.Code.Exceptions;
using gex.Code.ExtensionMethods;
using gex.Common.Models.Search;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Trace;
using System;
using System.Collections.Generic;
using System.Linq;

namespace gex.Services.Search {
    public class SearchAstBuilder {

        private readonly ILogger<SearchAstBuilder> _Logger;

        public SearchAstBuilder(ILogger<SearchAstBuilder> logger) {
            _Logger = logger;
        }

        public SearchAst Build(List<SearchToken> input) {
            SearchNode root = new(SearchNodeType.AND, new SearchToken(SearchTokenType.DEFAULT, ""), null);

            if (input.Count == 0) {
                return new SearchAst(root);
            }

            SearchTokenStream tokens = new(input);
            tokens.MoveNext();

            SearchToken? iter = tokens.Current;
            Stack<SearchNode> stack = [];
            stack.Push(root);

            Stack<PreviousFieldNameOp> previousStack = [];
            previousStack.Push(new PreviousFieldNameOp(null, null));

            SearchToken? previousFieldName = null;
            SearchToken? previousFieldOp = null;

            // _c(reate) a node with the parent as the node on top of the stack
            SearchNode _c(SearchNodeType type, SearchToken token) => new SearchNode(type, token, stack.Peek());

            void _pushPrev() {
                _Logger.LogTrace($"pushing previous field name//op onto previous stack [name={previousFieldName?.Value}] [op={previousFieldOp?.Value}]");
                previousStack.Push(new PreviousFieldNameOp(previousFieldName, previousFieldOp));
                previousFieldName = null;
                previousFieldOp = null;
            }

            void _popPrev() {
                _Logger.LogTrace($"popping previous field name//op off of previous stack");
                PreviousFieldNameOp prev = previousStack.Pop();
                previousFieldName = prev.Name;
                previousFieldOp = prev.Op;
            }

            while (iter != null) {
                _Logger.LogTrace($"AST iteration [iter.Type={iter.Type}] [iter.Value={iter.Value}] [parent={stack.Peek().Type}] [parent.Children count={stack.Peek().Children.Count}]");

                if (iter.Type == SearchTokenType.WORD) {
                    SearchToken name = iter;
                    SearchToken? op = null;
                    SearchToken? value = null;

                    if (tokens.PeekNext()?.Type == SearchTokenType.PARAMETERS_START) {
                        tokens.GetNext();

                        SearchNode complexField = _c(SearchNodeType.COMPLEX_FIELD, new SearchToken(SearchTokenType.FIELD, ""));
                        stack.Push(complexField);
                        _Logger.LogTrace($"pushing FIELD node to contain the name op, and value nodes");
                        _c(SearchNodeType.FIELD_NAME, iter);
                        _c(SearchNodeType.FIELD_OP, new SearchToken(SearchTokenType.OPERATOR, "="));

                        SearchNode fieldValue = _c(SearchNodeType.FIELD_VALUE, new SearchToken(SearchTokenType.PARAMETERS_START, ""));
                        _Logger.LogTrace($"pushing FIELD_VALUE node to contain the parameters");
                        stack.Push(fieldValue);

                        _Logger.LogTrace($"pushing a node to contain the parameters");
                        stack.Push(_c(SearchNodeType.AND, iter));
                        iter = tokens.GetNext();

                        _Logger.LogTrace($"WORD next token is PARAMETERS_START, beginning a complex field");
                        continue;
                    }

                    // implicitly use the previous field name if not given, allowing things like:
                    //      players: alice beth
                    // which will create two FIELD nodes, player=alice & player=beth
                    if (previousFieldOp != null && previousFieldName != null && tokens.PeekNext()?.Type != SearchTokenType.OPERATOR) {
                        op = previousFieldOp;

                        if (stack.Peek().Type == SearchNodeType.NOT) {
                            op = new SearchToken(SearchTokenType.OPERATOR, OperatorNegations.GetValueOrDefault(previousFieldOp.Value)
                                ?? throw new SearchAstParseException(iter, $"missing negation for operator '{op.Value}' (only !, =, [ and ] have negations)")
                            );
                            stack.Pop();
                        }

                        value = iter;
                        name = previousFieldName;

                        _Logger.LogTrace($"using implicit field name [field name={name.Value}] [field value={value.Value}]");
                    } else if (tokens.PeekNext()?.Type == SearchTokenType.NOT || tokens.PeekNext()?.Type == SearchTokenType.OPERATOR) {
                        bool negateOperator = tokens.PeekNext()!.Type == SearchTokenType.NOT;
                        if (negateOperator) {
                            _Logger.LogTrace($"next token is a NOT, getting it out of the stream, and negating the next OPERATOR");
                            tokens.GetNext();
                        }

                        op = tokens.GetNext() ?? throw new SearchAstParseException(iter, $"failed to get OPERATOR token from next token");
                        if (negateOperator == true) {
                            op.Value = new string(
                                OperatorNegations.GetValueOrDefault(op.Value)
                                ?? throw new SearchAstParseException(iter, $"missing negation for operator '{op.Value}' (only !, =, [ and ] have negations)")
                            );
                        }

                        if (op.Value == ":") {
                            op.Value = SearchOp.EQ;
                        }

                        SearchToken valueToken = tokens.GetNext()
                            ?? throw new SearchAstParseException(iter, $"missing value token when an OPERATOR token was provided");

                        if (valueToken.Type == SearchTokenType.NOT) {
                            _Logger.LogTrace($"token after the OPERATOR is NOT, negating the OPERATOR and advancing the stream for next WORD");
                            op.Value = OperatorNegations.GetValueOrDefault(op.Value)
                                ?? throw new SearchAstParseException(iter, $"missing negation for operator '{op.Value}' (only !, =, [ and ] have negations)");

                            valueToken = tokens.GetNext()
                                ?? throw new SearchAstParseException(iter, $"missing token after NOT token in FIELD node");
                        }

                        if (valueToken.Type == SearchTokenType.OPERATOR) {
                            if (valueToken.Value == ":") {
                                valueToken.Value = SearchOp.EQ;
                            }

                            if (op.Value != SearchOp.EQ && op.Value != SearchOp.LT && op.Value != SearchOp.GT) {
                                throw new SearchAstParseException(iter, $"can only chain = and : when using operators");
                            }

                            _Logger.LogTrace($"token after the OPERATOR is another OPERATOR, checking for valid ops");

                            if (op.Value == SearchOp.EQ) {
                                if (valueToken.Value == SearchOp.GT) {
                                    op.Value = SearchOp.GTE;
                                } else if (valueToken.Value == SearchOp.LT) {
                                    op.Value = SearchOp.LTE;
                                } else if (valueToken.Value == SearchOp.CONTAINS || valueToken.Value == SearchOp.ENDS_WITH || valueToken.Value == SearchOp.STARTS_WITH) {
                                    op.Value = valueToken.Value;

                                } else {
                                    throw new SearchAstParseException(iter, $"invalid operator '{valueToken.Value}' (which followed an {op.Value})");
                                }

                            } else if (op.Value == SearchOp.LT) {
                                if (valueToken.Value == SearchOp.EQ) {
                                    op.Value = SearchOp.LTE;
                                } else {
                                    throw new SearchAstParseException(iter, $"invalid operator '{valueToken.Value}' (which followed an {op.Value})");
                                }

                            } else if (op.Value == SearchOp.GT) {
                                if (valueToken.Value == SearchOp.EQ) {
                                    op.Value = SearchOp.GTE;
                                } else {
                                    throw new SearchAstParseException(iter, $"invalid operator '{valueToken.Value}' (which followed an {op.Value})");
                                }
                            } else {
                                throw new SearchAstParseException(iter, $"invalid operator '{op.Value}', this operator cannot have any operators after it");
                            }

                            valueToken = tokens.GetNext()
                                ?? throw new SearchAstParseException(iter, $"missing token after OPERATOR token in FIELD node");
                        }

                        if (valueToken.Type != SearchTokenType.WORD) {
                            throw new SearchAstParseException(iter, $"missing WORD token after OPERATOR token");
                        }

                        value = valueToken;

                        previousFieldName = name;
                        previousFieldOp = op;
                        _Logger.LogTrace($"changed previous field name//op [name={name.Value}] [op={op.Value}]");
                    }

                    if (op == null || value == null) {
                        throw new SearchAstParseException(iter, $"missing operator or value for FIELD node (has op {op != null}) (has value {value != null})");
                    }

                    name.Value = _FieldNameAlias(name.Value);

                    if (op.Value == ":") {
                        op.Value = SearchOp.EQ;
                    }

                    SearchNode field = _c(
                        ComplexFieldNames.Contains(name.Value) ? SearchNodeType.COMPLEX_FIELD : SearchNodeType.BASIC_FIELD,
                        new SearchToken(SearchTokenType.FIELD, "")
                    );

                    stack.Push(field);
                    _Logger.LogTrace($"pushing FIELD node to contain the name, op and value");
                    _c(SearchNodeType.FIELD_NAME, name);
                    _c(SearchNodeType.FIELD_OP, op);
                    _c(SearchNodeType.FIELD_VALUE, value);
                    stack.Pop();

                    _Logger.LogTrace($"created field [name={name.Value}] [op={op.Value}] [value={value.Value}]");

                    if (stack.Peek().Type == SearchNodeType.OR) {
                        SearchToken? next = tokens.PeekNext();
                        if (next != null && next.Type != SearchTokenType.OR_CONTINUE && next.Type != SearchTokenType.GROUP_END && next.Type != SearchTokenType.PARAMETERS_END) {
                            _Logger.LogTrace($"after FIELD, next token isn't an OR_CONTINUE, and in an OR, popping the OR off (is a {next.Type})");
                            stack.Pop();
                        }
                    }
                }

                // PARAMETERS_START
                else if (iter.Type == SearchTokenType.PARAMETERS_START) {
                    // only occurs when an implicit name field has been given to a FIELD token

                    SearchNode parent = stack.Peek();
                    if (parent.Children.Count == 0) {
                        throw new SearchAstParseException(iter, $"got a PARAMETERS_START when the parent had no children");
                    }

                    SearchNode child = parent.Children[^1];
                    if (child.Type != SearchNodeType.COMPLEX_FIELD) {
                        throw new SearchAstParseException(iter, $"expected a FIELD node when using an implicit name on a complex field (was a {child.Type}) instead");
                    }

                    if (child.Children.Count != 3) {
                        throw new SearchAstParseException(iter, $"expected FIELD node to contain 3 children (had {child.Children.Count} instead)");
                    }

                    // player:alice(position:air) => player(name:alice & position:air)
                    // take FIELD VALUE, push to the FIELD node with a new FIELD_NAME implicitly of name

                    SearchNode fieldName = child.Children[0];
                    SearchNode fieldOp = child.Children[1];
                    SearchNode fieldValue = child.Children[2];

                    // remove the OP and VALUE children of the FIELD
                    child.Children.RemoveAt(2);
                    child.Children.RemoveAt(1);

                    stack.Push(child);

                    _c(SearchNodeType.FIELD_OP, new SearchToken(SearchTokenType.OPERATOR, SearchOp.EQ));
                    stack.Push(_c(SearchNodeType.FIELD_VALUE, new SearchToken(SearchTokenType.PARAMETERS_START, "")));
                    stack.Push(_c(SearchNodeType.AND, iter));

                    SearchNode nameNode = _c(SearchNodeType.BASIC_FIELD, child.Token);
                    stack.Push(nameNode);

                    _Logger.LogTrace($"for PARAMETERS_START, pushed FIELD, FIELD_VALUE, AND, then FIELD");

                    SearchNode name = _c(SearchNodeType.FIELD_NAME, new SearchToken(SearchTokenType.WORD, "name"));
                    _c(SearchNodeType.FIELD_OP, fieldOp.Token);
                    _c(SearchNodeType.FIELD_VALUE, fieldValue.Token);
                    stack.Pop();
                    _Logger.LogTrace($"for PARAMETERS_START, popped FIELD off");

                    _pushPrev();
                }

                // PARAMETERS_END
                else if (iter.Type == SearchTokenType.PARAMETERS_END) {
                    SearchNode group = stack.Pop(); // pop the AND/OR off
                    SearchNode fieldValue = stack.Pop(); // pop the FIELD_VALUE off
                    SearchNode field = stack.Pop(); // pop the FIELD off
                    _Logger.LogTrace($"got PARAMETERS_END, popping 3 [value={fieldValue.Type}] [field={field.Type}] [group={group.Type} (want OR/AND)]");

                    _popPrev();
                }

                // GROUP_START
                else if (iter.Type == SearchTokenType.GROUP_START) {
                    // if the next token is an OR_CONTINUE, this is an OR node, else it's an AND node

                    // iterate tokens until either a GROUP_END is found, or an OR_CONTINUE
                    // for a GROUP_END, this means this is an implicit AND node, 

                    uint i = 1;
                    SearchToken? token = null;
                    while (true) {
                        token = tokens.Peek(i);
                        if (token == null) {
                            break;
                        }

                        if (token.Type == SearchTokenType.OR_CONTINUE) {
                            break;
                        }

                        if (token.Type == SearchTokenType.GROUP_END) {
                            break;
                        }

                        i += 1;
                    }

                    if (token == null) {
                        throw new SearchAstParseException(iter, $"missing a OR_CONTINUE or GROUP_END in the token stream");
                    }

                    _pushPrev();

                    SearchNodeType type = token.Type == SearchTokenType.OR_CONTINUE ? SearchNodeType.OR : SearchNodeType.AND;

                    stack.Push(_c(type, iter));
                    _Logger.LogTrace($"pushed node because of GROUP_START token [type={type}]");
                }

                // GROUP_END
                else if (iter.Type == SearchTokenType.GROUP_END) {
                    if (stack.Count < 2) {
                        throw new SearchAstParseException(iter, $"stack is empty, cannot end a group");
                    }

                    SearchNode parent = stack.Peek();

                    _Logger.LogTrace($"got GROUP_END, popping");
                    stack.Pop();

                    _popPrev();
                }

                // OR_CONTINUE
                else if (iter.Type == SearchTokenType.OR_CONTINUE) {
                    _Logger.LogTrace($"got OR_CONTINUE");

                    SearchNode parent = stack.Peek();
                    if (parent.Type == SearchNodeType.AND) {

                        // this is the root node, keep it as an AND
                        if (parent.Parent == null && parent.Children.Count > 1) {

                            _Logger.LogTrace($"this is the first child of an AND node, pushing an OR node to stack and taking a child if needed");

                            // parent is set AFTER the child check is done
                            SearchNode or = new(SearchNodeType.OR, SearchToken.GROUP_START, null);

                            if (parent.Children.Count > 0) {
                                // if the parent has at least one child, and the last child has the same field name,
                                // create a new OR node, and take the last child of the parent
                                SearchNode child = parent.Children[^1];
                                if (child.Type == SearchNodeType.BASIC_FIELD || child.Type == SearchNodeType.COMPLEX_FIELD) {
                                    if (child.Children[0].Type == SearchNodeType.FIELD_NAME
                                        && tokens.PeekNext()?.Type == SearchTokenType.WORD) {

                                        parent.Children.RemoveAt(parent.Children.Count - 1);

                                        _Logger.LogTrace($"pushing OR node as parent's child last node is a FIELD_NAME and the value doesn't match");
                                        or.Children.Add(child);
                                        child.Parent = or;
                                    }
                                }
                            }

                            parent.Children.Add(or);
                            or.Parent = parent;
                            stack.Push(or);
                        } else if (parent.Parent == null) {
                            _Logger.LogTrace($"parent is null with <= 1 children, making new OR node and putting parent's children into it");
                            SearchNode or = new(SearchNodeType.OR, SearchToken.GROUP_START, null);

                            foreach (SearchNode child in parent.Children.ToList()) {
                                child.Parent = or;
                                or.Children.Add(child);
                                parent.Children.Remove(child);
                            }

                            parent.Children.Add(or);
                            or.Parent = parent;

                            stack.Push(or);
                        } else {
                            parent.Type = SearchNodeType.OR;
                            _Logger.LogTrace($"changed parent type to OR (from AND) due to OR_CONTINUE");
                        }
                    }
                }

                // NOT
                else if (iter.Type == SearchTokenType.NOT) {
                    SearchNode not = new(SearchNodeType.NOT, iter, null);
                    stack.Push(not);
                    _Logger.LogTrace($"pushing NOT node to be used on whatever is next");
                }

                // OPERATOR
                else if (iter.Type == SearchTokenType.OPERATOR) {
                    throw new SearchAstParseException(iter, $"unexpected OPERATOR token (OPERATOR tokens are consumsed when handling a WORD token)");
                }

                // END
                else if (iter.Type == SearchTokenType.END) {
                    break;
                }

                // fallback
                else {
                    throw new NotImplementedException($"unhandled token type: {iter.Type}");
                }

                iter = tokens.GetNext();
            }

            if (tokens.MoveNext() == true) {
                throw new SearchAstParseException(null, $"invalid token list: expected MoveNext to fail after consuming all tokens, but have {tokens.Current}");
            }

            // for an OR node without explicit braces, assume the OR node ends at the end of tokens
            if (stack.Count == 2 && stack.Peek().Type == SearchNodeType.OR) {
                _Logger.LogTrace($"found OR on top of stack with 2 nodes, assuming OR is child of AND, popping OR off");
                stack.Pop();
            }

            if (stack.Count > 1) {
                throw new SearchAstParseException(null, $"invalid token list: expected one {nameof(SearchNode)} in stack after consuming all tokens, had {stack.Count} instead");
            }

            SearchNode treeRoot = stack.PopOrDefault()
                ?? throw new SearchAstParseException(null, $"failed to get root tree node, stack has no nodes left on it (did a double pop occur?)");

            void FixAndWithOrChildren(SearchNode node) {
                // skip the root node by checking if parent is null
                if (node.Parent != null 
                    && node.Type == SearchNodeType.AND && node.Children.Count == 1 && node.Children[0].Type == SearchNodeType.OR) {

                    node.Parent.Children.Remove(node);

                    SearchNode child = node.Children[0];
                    child.Parent = node.Parent;
                    child.Parent.Children.Add(child);

                    return;
                }

                foreach (SearchNode child in node.Children.ToList()) { // copy list
                    FixAndWithOrChildren(child);
                }
            }

            FixAndWithOrChildren(treeRoot);

            // it's fine for like a NOT node to have 0 children, as it's the only node
            if ((treeRoot.Type == SearchNodeType.AND || treeRoot.Type == SearchNodeType.OR) && treeRoot.Children.Count == 0) {
                throw new SearchAstParseException(null, $"invalid token list: expected root {nameof(SearchNode)} to have >0 children, had {treeRoot.Children.Count} instead");
            }

            return new SearchAst(treeRoot);
        }

        /// <summary>
        ///     list of fields that are complex
        /// </summary>
        private static HashSet<string> ComplexFieldNames = [
            "player",
            "map",
            "game_settings", "map_settings", "host_settings", "lobby_settings",
        ];

        /// <summary>
        ///     list of alises for field names
        /// </summary>
        private static readonly Dictionary<string, string> FieldNameAliases = new() {
            // player
            { "p", "player" },
            { "players", "player" },

            // engine
            { "e", "engine" },
            { "eng", "engine" },
            { "engines", "engine" },
            
            // map
            { "m", "map" },
            { "maps", "map" },

            // gamemode
            { "gm", "gamemode" },
            { "mode", "gamemode" }
        };

        /// <summary>
        ///     when a NOT token shows up, it negates the next operator or previous operator if the next token is a WORD
        /// </summary>
        private static readonly Dictionary<string, string> OperatorNegations = new() {
            // equals => not equals
            { ":", SearchOp.NOT },
            { "=", SearchOp.NOT },

            { "[", SearchOp.GT }, // less than or equal => greater than
            { "]", SearchOp.LT }, // greater than or equal <= less than

            { ">", SearchOp.LTE }, // greater than => less than or equal
            { "<", SearchOp.GTE }, // less than => greater than or equal
        };

        /// <summary>
        ///     get the normalized field name if aliased
        /// </summary>
        /// <param name="fieldName">field name, may or may not be an alias</param>
        private static string _FieldNameAlias(string fieldName) => FieldNameAliases.GetValueOrDefault(fieldName) ?? fieldName;

        private class PreviousFieldNameOp {
            public SearchToken? Name;
            public SearchToken? Op;

            public PreviousFieldNameOp(SearchToken? name, SearchToken? op) {
                this.Name = name;
                this.Op = op;
            }
        }

    }
}
