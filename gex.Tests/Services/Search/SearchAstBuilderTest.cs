using gex.Code.Exceptions;
using gex.Common.Models.Search;
using gex.Services.Search;
using gex.Tests.Util;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace gex.Tests.Services.Search {

    [TestClass]
    public class SearchAstBuilderTest {

        /// <summary>
        ///     just a basic field=blah
        /// </summary>
        [TestMethod]
        public void Test_BasicField() {
            // engine:105
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure that both a field name of 'engines' and 'e' are alised to 'engine'
        /// </summary>
        [TestMethod]
        public void Test_BasicField_WithAlias() {
            // engines: 105
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engines"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            List<Action<SearchNode>> children = [
                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                ]),
            ];

            SearchAst ast1 = _a(tokens);
            _CheckNodeTree(ast1.Root, SearchNodeType.AND, children);

            tokens[0].Value = "e";
            SearchAst ast2 = _a(tokens);
            _CheckNodeTree(ast2.Root, SearchNodeType.AND, children);
        }

        /// <summary>
        ///     ensure two fields back to back work
        /// </summary>
        [TestMethod]
        public void Test_SimpleFields() {
            // engine: 105 engine: 104
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "104")
            ];

            SearchAst ast1 = _a(tokens);

            // engine=105 AND engine=104
            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "104"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure implict field names are carried across fields
        /// </summary>
        [TestMethod]
        public void Test_BasicField_WithImplicitFieldName() {
            // engine: 105 104
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                new SearchToken(SearchTokenType.WORD, "104")
            ];

            SearchAst ast1 = _a(tokens);

            // engine=105 AND engine=104
            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "104"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure implict field names are carried across fields, with 2 fields
        /// </summary>
        [TestMethod]
        public void Test_TwoField_WithImplicitFieldName() {
            // engine: 105 104 min_os=10 15
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                new SearchToken(SearchTokenType.WORD, "104"),
                new SearchToken(SearchTokenType.WORD, "min_os"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "10"),
                new SearchToken(SearchTokenType.WORD, "15"),
            ];

            SearchAst ast1 = _a(tokens);

            // engine=105 AND engine=104 AND min_os=10 AND min_os=15
            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "104"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "min_os"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "10"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "min_os"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "15"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a complex field without any the implicit name field is parsed
        /// </summary>
        [TestMethod]
        public void Test_ComplexField_NoImplicitNameField() {
            // player(name=alice position:air)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "name"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "air"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "air"),
                                ])
                            ])
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a complex field without any the implicit name field is parsed
        /// </summary>
        [TestMethod]
        public void Test_ComplexField_NoImplicitNameField_UsingOr() {
            // player(name=alice | position:air)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "name"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "alice"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "air"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    // player=(name=alice OR position=air)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "air"),
                                ])
                            ])
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a complex field without any the implicit name field is parsed
        /// </summary>
        [TestMethod]
        public void Test_BasicField_And_ComplexField_NoImplicitNameField() {
            // engine=105 player(name=alice position:air)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "105"),
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "name"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "air"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    // engine=105
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),

                    // player=(name=alice AND position=air)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "air"),
                                ])
                            ])
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a complex field without any the implicit name field followed by a basic field is parsed
        /// </summary>
        [TestMethod]
        public void Test_ComplexField_NoImplicitNameField_And_BasicField() {
            // player(name=alice position:air) engine=105
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "name"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "air"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    // player=(name=alice AND position=air)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "air"),
                                ])
                            ])
                        ]),
                    ]),

                    // engine=105
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a complex field without any the implicit name field followed by a basic field is parsed
        /// </summary>
        [TestMethod]
        public void Test_ComplexField_WithImplicitNameField() {
            // player:alice(position:air)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "air"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    // player=(name=alice AND position=air)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "air"),
                                ])
                            ])
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a complex field without any the implicit name field followed by a basic field is parsed
        /// </summary>
        [TestMethod]
        public void Test_TwoComplexField_WithImplicitNameField() {
            // player:alice(position:air) player:beth(position:air)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "air"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "beth"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "front"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    // player=(name=alice AND position=air)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "air"),
                                ])
                            ])
                        ]),
                    ]),

                    // player=(name=beth AND position=front)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "beth"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "front"),
                                ])
                            ])
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a complex field without any the implicit name field followed by a basic field is parsed
        /// </summary>
        [TestMethod]
        public void Test_TwoComplexField_WithImplicitNameField_AndOneWithout() {
            // player(name:alice position:air) player:beth(position:air)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "name"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "air"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "beth"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "front"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    // player=(name=alice AND position=air)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "air"),
                                ])
                            ])
                        ]),
                    ]),

                    // player=(name=beth AND position=front)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "beth"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "front"),
                                ])
                            ])
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure simple OR
        /// </summary>
        [TestMethod]
        public void Test_BasicField_Or() {
            // engine:105 | engine:104
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "104"),
            ];

            SearchAst ast1 = _a(tokens);

            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "104"),
                        ]),
                    ])
                ]
            );
        }

        /// <summary>
        ///     ensure OR between 3 fields
        /// </summary>
        [TestMethod]
        public void Test_BasicField_Or_3_WithBraces() {
            // { engine:105 | engine:104 | engine:103 }
            List<SearchToken> tokens = [
                SearchToken.GROUP_START,
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "104"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "103"),
                SearchToken.GROUP_END,
            ];

            SearchAst ast1 = _a(tokens);

            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "104"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "103"),
                        ]),
                    ])
                ]
            );
        }

        /// <summary>
        ///     ensure OR between 3 fields
        /// </summary>
        [TestMethod]
        public void Test_BasicField_Or_3_NoBraces() {
            // engine:105 | engine:104 | engine:103
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "104"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "103"),
            ];

            SearchAst ast1 = _a(tokens);

            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "104"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "103"),
                        ]),
                    ])
                ]
            );
        }

        /// <summary>
        ///     ensure an AND followed by an OR parses
        /// </summary>
        [TestMethod]
        public void Test_BasicField_AndThenOr() {
            // engine:105 gamemode:duel | gamemode:small
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "duel"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "small"),
            ];

            SearchAst ast1 = _a(tokens);

            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "duel"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "small"),
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure an OR followed by an AND parses
        /// </summary>
        [TestMethod]
        public void Test_BasicField_OrThenAnd() {
            // gamemode:duel | gamemode:small engine=105
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "duel"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "small"),
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            SearchAst ast1 = _a(tokens);

            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    // gamemode=duel | gamemode=small
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "duel"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "small"),
                        ]),
                    ]),

                    // engine=105
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure an AND followed by a grouped OR parses
        /// </summary>
        [TestMethod]
        public void Test_BasicField_GroupedOrThenAnd() {
            // { gamemode:duel | gamemode:small } engine=105
            List<SearchToken> tokens = [
                SearchToken.GROUP_START,
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "duel"),
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "small"),
                SearchToken.GROUP_END,
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            SearchAst ast1 = _a(tokens);

            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    // gamemode=duel | gamemode=small
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "duel"),
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "small"),
                        ]),
                    ]),

                    // engine=105
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     ensure a grouped OR followed by an AND parses
        /// </summary>
        [TestMethod]
        public void Test_GroupedAnd_Then_Or() {
            // { gamemode:duel | gamemode:small } engine=105
            List<SearchToken> tokens = [
                SearchToken.GROUP_START,
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "duel"),
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "105"),
                SearchToken.GROUP_END,
                SearchToken.OR_CONTINUE,
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "small"),
            ];

            SearchAst ast1 = _a(tokens);

            _CheckNodeTree(ast1.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        // ( gamemode:duel AND engine=105 )
                        (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "duel"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                            ]),
                        ]),

                        // gamemode = small
                        (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                            (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                            (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "small"),
                        ]),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     test NOT before a field name
        /// </summary>
        [TestMethod]
        public void Test_Not_BeforeFieldName_SingleField() {
            // -engine=105
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.NOT, "!"),
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.NOT),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     test NOT before an operator
        /// </summary>
        [TestMethod]
        public void Test_Not_BeforeOperator_SingleField() {
            // engine != 105
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.NOT, "!"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.NOT),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     test NOT after an operator
        /// </summary>
        [TestMethod]
        public void Test_Not_AfterOperator_SingleField() {
            // engine=!105
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "engine"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.NOT, "!"),
                new SearchToken(SearchTokenType.WORD, "105"),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "engine"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.NOT),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "105"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     test a NOT within an AND node is correctly interpreted
        /// </summary>
        [TestMethod]
        public void Test_BasicFieldName_WithNegation() {
            // player: alice beth ! cat map:supreme mode: duel
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.WORD, "beth"),
                new SearchToken(SearchTokenType.NOT, "!"),
                new SearchToken(SearchTokenType.WORD, "cat"),
                new SearchToken(SearchTokenType.WORD, "map"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "supreme"),
                new SearchToken(SearchTokenType.WORD, "mode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "duel"),
            ];

            SearchAst ast = _a(tokens);

            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "beth"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.NOT),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "cat"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "map"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "supreme"),
                    ]),
                    (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "duel"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     test a NOT within an AND node is correctly interpreted
        /// </summary>
        [TestMethod]
        public void Test_TwoAnds_Between_Or() {
            // { player: alice beth } | { map: supreme mode: duel }
            List<SearchToken> tokens = [
                SearchToken.GROUP_START,
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.WORD, "beth"),
                SearchToken.GROUP_END,
                SearchToken.OR_CONTINUE,
                SearchToken.GROUP_START,
                new SearchToken(SearchTokenType.WORD, "map"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "supreme"),
                new SearchToken(SearchTokenType.WORD, "gamemode"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "duel"),
                SearchToken.GROUP_END,
            ];

            SearchAst ast = _a(tokens);

            // (player = alice AND player = beth) OR (map = supreme AND mode = duel)
            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.OR, [
                        (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                            (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "beth"),
                            ])
                        ]),
                        (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                            (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "map"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "supreme"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "gamemode"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "duel"),
                            ])
                        ])
                    ])
                ]
            );
        }

        /// <summary>
        ///     test a NOT within an AND node is correctly interpreted
        /// </summary>
        [TestMethod]
        public void Test_ComplexField_And_Not_ImplicitComplexField() {
            // player:alice(skill>20) !beth
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.PARAMETERS_START, ""),
                new SearchToken(SearchTokenType.WORD, "skill"),
                new SearchToken(SearchTokenType.OPERATOR, ">"),
                new SearchToken(SearchTokenType.WORD, "20"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ""),
                new SearchToken(SearchTokenType.NOT, "!"),
                new SearchToken(SearchTokenType.WORD, "beth"),
            ];

            SearchAst ast = _a(tokens);

            // player(name=alice & skill>20) player != beth
            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    // player=(name=alice AND skill>20)
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                        (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                            (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                                ]),
                                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "skill"),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.GT),
                                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "20"),
                                ])
                            ])
                        ]),
                    ]),

                    // !beth
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.NOT),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "beth"),
                    ]),
                ]
            );
        }

        /// <summary>
        ///     test combining operators for greater than or equal
        /// </summary>
        [TestMethod]
        public void Test_Query_PlayerImplicitRole() {
            // player(name=alice position=geo position=sea)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.PARAMETERS_START, "("),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "geo"),
                new SearchToken(SearchTokenType.WORD, "sea"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ")"),
            ];

            // player=(name=alice position=geo position=sea)
            SearchAst ast1 = _a(tokens);
            _CheckNodeTree(ast1.Root, SearchNodeType.AND, [
                (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                    (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                        (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "geo"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "sea"),
                            ]),
                        ])
                    ]),
                ])
            ]);
        }

        /// <summary>
        ///     test combining operators for greater than or equal
        /// </summary>
        [TestMethod]
        public void Test_Query_PreviousNameOp_GroupStack() {
            // player(name=alice position=geo position=sea)
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
                new SearchToken(SearchTokenType.PARAMETERS_START, "("),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "geo"),
                new SearchToken(SearchTokenType.WORD, "sea"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ")"),
                new SearchToken(SearchTokenType.NOT, "!"),
                new SearchToken(SearchTokenType.WORD, "beth"),
            ];

            // player=(name=alice position=geo position=sea)
            SearchAst ast1 = _a(tokens);
            _CheckNodeTree(ast1.Root, SearchNodeType.AND, [
                (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                    (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                        (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "name"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "geo"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "sea"),
                            ]),
                        ])
                    ]),
                ]),

                // !beth
                (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.NOT),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "beth"),
                ]),
            ]);
        }

        /// <summary>
        ///     test combining operators for greater than or equal
        /// </summary>
        [TestMethod]
        public void Test_Query_ComplexField_ThenMap_ThenNegatedPlayer() {
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.PARAMETERS_START, "("),
                new SearchToken(SearchTokenType.WORD, "position"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "second front"),
                new SearchToken(SearchTokenType.WORD, "skill"),
                new SearchToken(SearchTokenType.OPERATOR, ">"),
                new SearchToken(SearchTokenType.WORD, "50"),
                new SearchToken(SearchTokenType.WORD, "won"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "true"),
                new SearchToken(SearchTokenType.PARAMETERS_END, ")"),
                new SearchToken(SearchTokenType.WORD, "map"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "supreme"),
                new SearchToken(SearchTokenType.NOT, "-"),
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
            ];

            // player=(position:"second front" skill>50 won:true) map:supreme -player:alice
            SearchAst ast1 = _a(tokens);
            _CheckNodeTree(ast1.Root, SearchNodeType.AND, [
                (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                    (node) => _CheckNodeTree(node, SearchNodeType.FIELD_VALUE, [
                        (node) => _CheckNodeTree(node, SearchNodeType.AND, [
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "position"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "second front"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "skill"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.GT),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "50"),
                            ]),
                            (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                                (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "won"),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                                (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "true"),
                            ]),
                        ])
                    ]),
                ]),

                // map:supreme
                (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "map"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.EQ),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "supreme"),
                ]),

                // -player:alice
                (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.NOT),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                ]),
            ]);
        }

        /// <summary>
        ///     test valid operator combinations that they parse correctly, NOT that they produce the correct combined operator
        /// </summary>
        [TestMethod]
        public void Test_CombineOperator_EnsureValid() {
            List<List<SearchToken>> testTokens = [
                [ new SearchToken(SearchTokenType.OPERATOR, ":"), new SearchToken(SearchTokenType.OPERATOR, ">") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ":"), new SearchToken(SearchTokenType.OPERATOR, "<") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "="), new SearchToken(SearchTokenType.OPERATOR, ">") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "="), new SearchToken(SearchTokenType.OPERATOR, "<") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ">"), new SearchToken(SearchTokenType.OPERATOR, "=") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ">"), new SearchToken(SearchTokenType.OPERATOR, ":") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "<"), new SearchToken(SearchTokenType.OPERATOR, "=") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "<"), new SearchToken(SearchTokenType.OPERATOR, ":") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "="), new SearchToken(SearchTokenType.OPERATOR, "*") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "="), new SearchToken(SearchTokenType.OPERATOR, "^") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "="), new SearchToken(SearchTokenType.OPERATOR, "$") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ":"), new SearchToken(SearchTokenType.OPERATOR, "*") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ":"), new SearchToken(SearchTokenType.OPERATOR, "^") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ":"), new SearchToken(SearchTokenType.OPERATOR, "$") ],
            ];

            foreach (List<SearchToken> tokens in testTokens) {
                List<SearchToken> used = [
                    new SearchToken(SearchTokenType.WORD, "engine"),
                    ..tokens,
                    new SearchToken(SearchTokenType.WORD, "105"),
                ];

                SearchAst ast = _a(used);
            }
        }

        [TestMethod]
        public void Test_CombineOperator_Contains() {
            // player:*alice
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.OPERATOR, "*"),
                new SearchToken(SearchTokenType.WORD, "alice"),
            ];

            SearchAst ast = _a(tokens);

            // player * alice (contains)
            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.CONTAINS),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                    ]),
                ]
            );
        }

        [TestMethod]
        public void Test_CombineOperator_StartsWith() {
            // player:^alice
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.OPERATOR, "^"),
                new SearchToken(SearchTokenType.WORD, "alice"),
            ];

            SearchAst ast = _a(tokens);

            // player ^ alice (starts with)
            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.STARTS_WITH),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                    ]),
                ]
            );
        }

        [TestMethod]
        public void Test_CombineOperator_EndsWith() {
            // player:$alice
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.OPERATOR, "$"),
                new SearchToken(SearchTokenType.WORD, "alice"),
            ];

            SearchAst ast = _a(tokens);

            // player $ alice (starts with)
            _CheckNodeTree(ast.Root,
                SearchNodeType.AND,
                [
                    (node) => _CheckNodeTree(node, SearchNodeType.COMPLEX_FIELD, [
                        (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player"),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.ENDS_WITH),
                        (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "alice"),
                    ]),
                ]
            );
        }

        [TestMethod]
        public void Test_CombineOperator_EqualLessThan() {
            // player_count = > 10
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player_count"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.OPERATOR, "<"),
                new SearchToken(SearchTokenType.WORD, "10"),
            ];

            List<Action<SearchNode>> children = [
                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player_count"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.LTE),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "10"),
                ]),
            ];

            tokens[1].Value = "=";
            tokens[2].Value = "<";
            SearchAst ast1 = _a(tokens);
            _CheckNodeTree(ast1.Root, SearchNodeType.AND, children);

            tokens[1].Value = ":";
            tokens[2].Value = "<";
            SearchAst ast2 = _a(tokens);
            _CheckNodeTree(ast2.Root, SearchNodeType.AND, children);

            tokens[1].Value = "<";
            tokens[2].Value = "=";
            SearchAst ast3 = _a(tokens);
            _CheckNodeTree(ast3.Root, SearchNodeType.AND, children);

            tokens[1].Value = "<";
            tokens[2].Value = ":";
            SearchAst ast4 = _a(tokens);
            _CheckNodeTree(ast4.Root, SearchNodeType.AND, children);
        }

        /// <summary>
        ///     test combining operators for greater than or equal
        /// </summary>
        [TestMethod]
        public void Test_CombineOperator_EqualGreaterThan() {
            // player_count = > 10
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player_count"),
                new SearchToken(SearchTokenType.OPERATOR, "="),
                new SearchToken(SearchTokenType.OPERATOR, ">"),
                new SearchToken(SearchTokenType.WORD, "10"),
            ];

            List<Action<SearchNode>> children = [
                (node) => _CheckNodeTree(node, SearchNodeType.BASIC_FIELD, [
                    (node) => _CheckNode(node, SearchNodeType.FIELD_NAME, "player_count"),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_OP, SearchOp.GTE),
                    (node) => _CheckNode(node, SearchNodeType.FIELD_VALUE, "10"),
                ]),
            ];

            tokens[1].Value = "=";
            tokens[2].Value = ">";
            SearchAst ast1 = _a(tokens);
            _CheckNodeTree(ast1.Root, SearchNodeType.AND, children);

            tokens[1].Value = ":";
            tokens[2].Value = ">";
            SearchAst ast2 = _a(tokens);
            _CheckNodeTree(ast2.Root, SearchNodeType.AND, children);

            tokens[1].Value = ">";
            tokens[2].Value = "=";
            SearchAst ast3 = _a(tokens);
            _CheckNodeTree(ast3.Root, SearchNodeType.AND, children);

            tokens[1].Value = ">";
            tokens[2].Value = ":";
            SearchAst ast4 = _a(tokens);
            _CheckNodeTree(ast4.Root, SearchNodeType.AND, children);
        }

        ///////////////////////////////////////////////////////////////////////////////////////////////////////////////
        // Tests that throw
        ///////////////////////////////////////////////////////////////////////////////////////////////////////////////

        /// <summary>
        ///     test a double operator throws an exception
        /// </summary>
        [TestMethod]
        public void Test_Errors_DoubleOperator() {
            // player : : alice
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.WORD, "player"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.OPERATOR, ":"),
                new SearchToken(SearchTokenType.WORD, "alice"),
            ];

            try {
                SearchAst ast = _a(tokens);
            } catch (Exception ex) {
                Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                Assert.AreEqual("invalid operator '=' (which followed an =)", ex.Message);
            }
        }

        /// <summary>
        ///     test a query that is only an operator throws
        /// </summary>
        [TestMethod]
        public void Test_Errors_OnlyOperator() {
            // :
            List<SearchToken> tokens = [
                new SearchToken(SearchTokenType.OPERATOR, ":"),
            ];

            try {
                SearchAst ast = _a(tokens);
            } catch (Exception ex) {
                Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                Assert.IsTrue(ex.Message.StartsWith("unexpected OPERATOR token"), $"wrong message. got: {ex.Message}");
            }
        }

        /// <summary>
        ///     test a query with invalid operator combos throws
        /// </summary>
        [TestMethod]
        public void Test_Errors_InvalidOperatorCombinations() {
            List<List<SearchToken>> testTokens = [
                [ new SearchToken(SearchTokenType.OPERATOR, ":"), new SearchToken(SearchTokenType.OPERATOR, "=") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ">"), new SearchToken(SearchTokenType.OPERATOR, ">") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "<"), new SearchToken(SearchTokenType.OPERATOR, "<") ],
                [ new SearchToken(SearchTokenType.OPERATOR, ">"), new SearchToken(SearchTokenType.OPERATOR, "*") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "*"), new SearchToken(SearchTokenType.OPERATOR, "!") ],
                [ new SearchToken(SearchTokenType.OPERATOR, "!"), new SearchToken(SearchTokenType.OPERATOR, "<") ],
            ];


            foreach (List<SearchToken> tokens in testTokens) {
                try {
                    SearchAst ast = _a(tokens);
                } catch (Exception ex) {
                    Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                    Assert.IsTrue(ex.Message.StartsWith("unexpected OPERATOR token"), $"wrong message. got: {ex.Message}");
                }
            }
        }

        /// <summary>
        ///     ensure throw on a GROUP_START with a missing GROUP_END
        /// </summary>
        [TestMethod]
        public void Test_Errors_GroupStart_JustStart() {
            // {
            List<SearchToken> tokens = [
                SearchToken.GROUP_START
            ];

            try {
                SearchAst ast = _a(tokens);
            } catch (Exception ex) {
                Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                Assert.IsTrue(ex.Message.StartsWith("missing a OR_CONTINUE or GROUP_END in the token stream"), $"wrong message. got: {ex.Message}");
            }
        }

        /// <summary>
        ///     ensure throw on a GROUP_START with a missing GROUP_END
        /// </summary>
        [TestMethod]
        public void Test_Errors_GroupStart_MissingEnd() {
            // {
            List<SearchToken> tokens = [
                SearchToken.GROUP_START,
                new SearchToken(SearchTokenType.WORD, "map"),
            ];

            try {
                SearchAst ast = _a(tokens);
            } catch (Exception ex) {
                Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                Assert.IsTrue(ex.Message.StartsWith("missing a OR_CONTINUE or GROUP_END in the token stream"), $"wrong message. got: {ex.Message}");
            }
        }

        /// <summary>
        ///     ensure throw on a GROUP_START with a missing GROUP_END
        /// </summary>
        [TestMethod]
        public void Test_Errors_GroupStart_OneValid_MissingEnd() {
            // { { map }
            List<SearchToken> tokens = [
                SearchToken.GROUP_START,
                SearchToken.GROUP_START,
                new SearchToken(SearchTokenType.WORD, "map"),
                new SearchToken(SearchTokenType.OPERATOR, SearchOp.EQ),
                new SearchToken(SearchTokenType.WORD, "true"),
                SearchToken.GROUP_END
            ];

            try {
                SearchAst ast = _a(tokens);
            } catch (Exception ex) {
                Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                Assert.IsTrue(ex.Message.StartsWith("invalid token list: expected one SearchNode in stack after consuming all tokens, had 2 instead"), $"wrong message. got: {ex.Message}");
            }
        }

        /// <summary>
        ///     ensure an exception for just a group end
        /// </summary>
        [TestMethod]
        public void Test_Errors_GroupEnd_Single() {
            // }
            List<SearchToken> tokens = [
                SearchToken.GROUP_END,
            ];

            try {
                SearchAst ast = _a(tokens);
            } catch (Exception ex) {
                Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                Assert.IsTrue(ex.Message.StartsWith("stack is empty"), $"wrong message. got: {ex.Message}");
            }
        }

        /// <summary>
        ///     ensure an exception for repeat GROUP_END tokens
        /// </summary>
        [TestMethod]
        public void Test_Errors_RepeatGroupEnd() {
            // } }
            List<SearchToken> tokens = [
                SearchToken.GROUP_END,
                SearchToken.GROUP_END,
            ];

            try {
                SearchAst ast = _a(tokens);
            } catch (Exception ex) {
                Assert.IsTrue(ex is SearchAstParseException, $"wanted a {nameof(SearchAstParseException)}, got a {ex.GetType().FullName} instead\n{ex.StackTrace}");
                Assert.IsTrue(ex.Message.StartsWith("stack is empty"), $"wrong message. got: {ex.Message}");
            }
        }

        // ============================================================================================================
        // helper functions
        // ============================================================================================================

        /// <summary>
        ///     helper function to build an AST tree
        /// </summary>
        /// <param name="tokens">tokens used to build the AST</param>
        /// <returns></returns>
        private SearchAst _a(List<SearchToken> tokens) {
            Console.WriteLine($"AST generating from: [{string.Join(", ", tokens.Select(iter => $"{iter.Type}{(iter.Value != "" ? (":" + iter.Value): "")}"))}]");
            Console.WriteLine($"{string.Join(" ", tokens.Select(iter => $"{(iter.Value == "" ? iter.Type : iter.Value)}"))}");

            SearchAstBuilder builder = new SearchAstBuilder(new TestLogger<SearchAstBuilder>());
            SearchAst ast = builder.Build(tokens);

            Console.WriteLine($"parsed AST: {ast.Print()}");
            _PrintAst(ast);

            Assert.IsNull(ast.Root.Parent);

            return ast;
        }

        private void _CheckNodeTree(SearchNode node, SearchNodeType type, List<Action<SearchNode>> childrenChecks) {
            Assert.AreEqual(type, node.Type);
            Assert.AreEqual(childrenChecks.Count, node.Children.Count, $"expected {childrenChecks.Count} children in {node}, has {node.Children.Count} instead");

            for (int i = 0; i < node.Children.Count; ++i) {
                SearchNode childNode = node.Children.ElementAt(i);
                Action<SearchNode> check = childrenChecks.ElementAt(i);

                check(childNode);
            }
        }

        private void _CheckNode(SearchNode node, SearchNodeType type, string value) {
            Assert.AreEqual(type, node.Type);
            Assert.AreEqual(value, node.Token.Value);
            Assert.AreEqual(0, node.Children.Count);
        }

        private void _PrintAst(SearchAst ast) {
            _PrintNode(ast.Root);
        }

        private void _PrintNode(SearchNode node) {
            Console.WriteLine($"{new string('\t', node.Depth + 1)}{node.Type} ({node.Token.Type}) {node.Token.Value}");

            foreach (SearchNode child in node.Children) {
                _PrintNode(child);
            }
        }

        private class NodeIter {

            public NodeIter(SearchNodeType type, SearchToken token) {
                Type = type;
                Token = token;
            }

            public NodeIter(SearchNode node) {
                Type = node.Type;
                Token = node.Token;
            }

            public SearchNodeType Type { get; set; }

            public SearchToken Token { get; set; }

        }


    }
}
