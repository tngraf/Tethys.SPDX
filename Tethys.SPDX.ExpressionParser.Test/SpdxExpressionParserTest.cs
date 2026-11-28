// ---------------------------------------------------------------------------
// <copyright file="SpdxExpressionParserTest.cs" company="Tethys">
//   Copyright (C) 2023-2026 T. Graf
// </copyright>
//
// Licensed under the Apache License, Version 2.0.
// SPDX-License-Identifier: Apache-2.0
//
// Unless required by applicable law or agreed to in writing,
// software distributed under the License is distributed on an
// "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND,
// either express or implied.
// ---------------------------------------------------------------------------


namespace Tethys.SPDX.ExpressionParser.Test
{
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Test of the SPDX expression parser.
    /// </summary>
    /// <example>
    /// Valid Expressions:
    ///   MIT
    ///   Apache-2.0
    ///   BSD-3-Clause
    ///   GPL-2.0
    ///   GPL-2.0-or-later
    ///   ISC
    ///   MIT and Apache-2.0
    ///   MIT and ISC and Apache-2.0
    ///   MIT OR Apache-2.0
    ///   MIT OR Apache-2.0 or GPL-2.0
    ///   GPL-2.0 with Autoconf-exception-2.0
    ///   GPL-2.0+
    ///   LicenseRef-siemens-DOM4J
    /// </example>
    [TestClass]
    public class SpdxExpressionParserTest
    {
        /// <summary>
        /// The SPDX licenses.
        /// </summary>
        private List<string> spdxLicenses;

        /// <summary>
        /// The SPDX exceptions.
        /// </summary>
        private List<string> spdxExceptions;

        [TestInitialize]
        public void TestInitialize()
        {
            this.spdxLicenses = new List<string>
            {
                "MIT",
                "Apache-2.0",
                "BSD-3-Clause",
                "GPL-2.0",
                "GPL-2.0-or-later",
                "ISC",
                "MPL-1.0",
                "0BSD",
                "EPL-1.0",
                "CC-BY-NC-1.0"
            };

            this.spdxExceptions = new List<string>
            {
                "Autoconf-exception-2.0",
                "Bison-exception-2.2",
                "GCC-exception-2.0",
                "Libtool-exception"
            };
        }

        /// <summary>
        /// Determines whether this is a SPDX identifier.
        /// </summary>
        /// <param name="expression">The expression.</param>
        /// <returns>
        ///   <c>true</c> if this is a SPDX identifier; otherwise, <c>false</c>.
        /// </returns>
        private bool IsSpdxIdentifier(string expression)
        {
            foreach (var spdxLicense in this.spdxLicenses)
            {
                if (spdxLicense.Equals(expression, StringComparison.InvariantCultureIgnoreCase))
                {
                    return true;
                } // if
            } // foreach

            return false;
        } // IsSpdxIdentifier()

        /// <summary>
        /// Determines whether this is a SPDX exception.
        /// </summary>
        /// <param name="expression">The expression.</param>
        /// <returns>
        ///   <c>true</c> if this is a SPDX exception; otherwise, <c>false</c>.
        /// </returns>
        public bool IsSpdxException(string expression)
        {
            foreach (var spdxLicense in this.spdxExceptions)
            {
                if (spdxLicense.Equals(expression, StringComparison.InvariantCultureIgnoreCase))
                {
                    return true;
                } // if
            } // foreach

            return false;
        } // IsSpdxException()

        [TestMethod]
        public void TestParseNoExpression()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
            {
                SpdxExpressionParser.Parse(null, null, null);
            });
        }

        [TestMethod]
        public void TestParseNoExpressionChecker()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
            {
                SpdxExpressionParser.Parse("MIT", null, null);
            });
        }

        [TestMethod]
        public void TestParseNoExceptionChecker()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() =>
            {
                SpdxExpressionParser.Parse("MIT", this.IsSpdxIdentifier, null);
            });
        }

        [TestMethod]
        public void TestEmptyExpression()
        {
            Assert.ThrowsExactly<SpdxExpressionException>(() =>
            {
                SpdxExpressionParser.Parse(
                    " ", this.IsSpdxIdentifier, this.IsSpdxException);
            });
        }

        /// <summary>
        /// Regression test for issue #10: the exact case from the issue
        /// must throw a <see cref="SpdxExpressionException"/> with a
        /// meaningful message.
        /// </summary>
        [TestMethod]
        public void TestExpressionEndingAndOperator()
        {
            var ex = Assert.ThrowsExactly<SpdxExpressionException>(
                () => SpdxExpressionParser.Parse(
                    "MIT AND", this.IsSpdxIdentifier, this.IsSpdxException));
            Assert.AreEqual("Unexpected end of expression, license expected.", ex.Message);
        } // TestExpressionEndingAndOperator()

        /// <summary>
        /// Regression test for issue #10: an expression ending in an operator
        /// must throw a <see cref="SpdxExpressionException"/> instead of
        /// recursing endlessly (uncatchable <see cref="StackOverflowException"/>).
        /// </summary>
        /// <param name="expression">The malformed expression.</param>
        [TestMethod]
        [DataRow("MIT AND")]
        [DataRow("MIT OR")]
        [DataRow("mit and")]
        [DataRow("MIT AND ISC AND")]
        [DataRow("MIT OR ISC OR")]
        [DataRow("MIT OR ISC AND")]
        [DataRow("(MIT OR ISC) AND")]
        [DataRow("MIT WITH Autoconf-exception-2.0 OR")]
        public void TestExpressionEndingInOperator(string expression)
        {
            Assert.ThrowsExactly<SpdxExpressionException>(() =>
            {
                SpdxExpressionParser.Parse(
                    expression, this.IsSpdxIdentifier, this.IsSpdxException);
            });
        } // TestExpressionEndingInOperator()

        /// <summary>
        /// An operator or scope without a license operand must throw
        /// a <see cref="SpdxExpressionException"/>.
        /// </summary>
        /// <param name="expression">The malformed expression.</param>
        [TestMethod]
        [DataRow("AND MIT")]
        [DataRow("OR")]
        [DataRow("(MIT AND)")]
        [DataRow("MIT AND )")]
        [DataRow("MIT AND AND ISC")]
        [DataRow("MIT OR OR ISC")]
        [DataRow("()")]
        [DataRow("Autoconf-exception-2.0")]
        public void TestInvalidMissingOperand(string expression)
        {
            Assert.ThrowsExactly<SpdxExpressionException>(() =>
            {
                SpdxExpressionParser.Parse(
                    expression, this.IsSpdxIdentifier, this.IsSpdxException);
            });
        } // TestInvalidMissingOperand()

        /// <summary>
        /// Tokens left over after a complete expression must throw
        /// a <see cref="SpdxExpressionException"/>.
        /// </summary>
        /// <param name="expression">The malformed expression.</param>
        [TestMethod]
        [DataRow("MIT ISC")]
        [DataRow("MIT )")]
        [DataRow("MIT WITH")]
        [DataRow("MIT WITH ISC")]
        [DataRow("(MIT OR ISC))")]
        [DataRow("(MIT OR ISC) (ISC)")]
        public void TestTrailingGarbage(string expression)
        {
            Assert.ThrowsExactly<SpdxExpressionException>(() =>
            {
                SpdxExpressionParser.Parse(
                    expression, this.IsSpdxIdentifier, this.IsSpdxException);
            });
        } // TestTrailingGarbage()

        [TestMethod]
        public void TestTrailingGarbageMessage()
        {
            var ex = Assert.ThrowsExactly<SpdxExpressionException>(
                () => SpdxExpressionParser.Parse(
                    "MIT ISC", this.IsSpdxIdentifier, this.IsSpdxException));
            Assert.AreEqual("Unexpected token: ISC", ex.Message);
        } // TestTrailingGarbageMessage()

        /// <summary>
        /// A scope that is not closed must throw
        /// a <see cref="SpdxExpressionException"/>.
        /// </summary>
        /// <param name="expression">The malformed expression.</param>
        [TestMethod]
        [DataRow("(MIT")]
        [DataRow("(MIT AND ISC")]
        [DataRow("((MIT OR ISC)")]
        public void TestUnbalancedScope(string expression)
        {
            var ex = Assert.ThrowsExactly<SpdxExpressionException>(
                () => SpdxExpressionParser.Parse(
                    expression, this.IsSpdxIdentifier, this.IsSpdxException));
            Assert.AreEqual("Unexpected end of expression.", ex.Message);
        } // TestUnbalancedScope()

        [TestMethod]
        public void TestSimple()
        {
            foreach (var spdxLicense in this.spdxLicenses)
            {
                var actual = SpdxExpressionParser.Parse(
                    spdxLicense, this.IsSpdxIdentifier, this.IsSpdxException);
                Assert.IsNotNull(actual);
                Assert.IsInstanceOfType(actual, typeof(SpdxLicenseExpression));
                var license = actual as SpdxLicenseExpression;
                Assert.IsNotNull(license);
                Assert.AreEqual(spdxLicense, license.Id);
                Assert.AreEqual(spdxLicense, actual.ToString());
            } // foreach
        }

        [TestMethod]
        public void TestSimpleAnd()
        {
            var actual = SpdxExpressionParser.Parse(
                "MIT and Apache-2.0", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.IsInstanceOfType(actual, typeof(SpdxAndExpression));
            var expr = actual as SpdxAndExpression;
            Assert.IsNotNull(expr);
            var left = expr.Left as SpdxLicenseExpression;
            Assert.IsNotNull(left);
            var right = expr.Right as SpdxLicenseExpression;
            Assert.IsNotNull(right);
            Assert.AreEqual("MIT", left.Id);
            Assert.AreEqual("Apache-2.0", right.Id);
            Assert.AreEqual("MIT AND Apache-2.0", actual.ToString());
        }

        [TestMethod]
        public void TestMultiAnd()
        {
            var actual = SpdxExpressionParser.Parse(
                "MIT and ISC and Apache-2.0", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.IsInstanceOfType(actual, typeof(SpdxAndExpression));
            var expr = actual as SpdxAndExpression;
            Assert.IsNotNull(expr);
            var left1 = expr.Left as SpdxLicenseExpression;
            Assert.IsNotNull(left1);
            Assert.IsInstanceOfType(expr.Right, typeof(SpdxAndExpression));

            var expr2 = expr.Right as SpdxAndExpression;
            Assert.IsNotNull(expr2);
            var left2 = expr2.Left as SpdxLicenseExpression;
            Assert.IsNotNull(left2);
            var right2 = expr2.Right as SpdxLicenseExpression;
            Assert.IsNotNull(right2);

            Assert.AreEqual("MIT", left1.Id);

            Assert.AreEqual("ISC", left2.Id);
            Assert.AreEqual("Apache-2.0", right2.Id);

            Assert.AreEqual("MIT AND ISC AND Apache-2.0", actual.ToString());
        }

        [TestMethod]
        public void TestSimpleOr()
        {
            var actual = SpdxExpressionParser.Parse(
                "MIT OR Apache-2.0", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.IsInstanceOfType(actual, typeof(SpdxOrExpression));
            var expr = actual as SpdxOrExpression;
            Assert.IsNotNull(expr);
            var left = expr.Left as SpdxLicenseExpression;
            Assert.IsNotNull(left);
            var right = expr.Right as SpdxLicenseExpression;
            Assert.IsNotNull(right);
            Assert.AreEqual("MIT", left.Id);
            Assert.AreEqual("Apache-2.0", right.Id);

            Assert.AreEqual("MIT OR Apache-2.0", actual.ToString());
        }

        [TestMethod]
        public void TestMultiOr()
        {
            var actual = SpdxExpressionParser.Parse(
                "MIT OR Apache-2.0 or GPL-2.0", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.IsInstanceOfType(actual, typeof(SpdxOrExpression));
            var expr = actual as SpdxOrExpression;
            Assert.IsNotNull(expr);
            Assert.IsInstanceOfType(expr.Left, typeof(SpdxOrExpression));
            var right1 = expr.Right as SpdxLicenseExpression;
            Assert.IsNotNull(right1);
            Assert.AreEqual("GPL-2.0", right1.Id);


            var expr2 = expr.Left as SpdxOrExpression;
            Assert.IsNotNull(expr2);
            var left2 = expr2.Left as SpdxLicenseExpression;
            Assert.IsNotNull(left2);
            var right2 = expr2.Right as SpdxLicenseExpression;
            Assert.IsNotNull(right2);

            Assert.AreEqual("MIT", left2.Id);
            Assert.AreEqual("Apache-2.0", right2.Id);

            Assert.AreEqual("MIT OR Apache-2.0 OR GPL-2.0", actual.ToString());
        }

        [TestMethod]
        public void TestWith()
        {
            var actual = SpdxExpressionParser.Parse(
                "GPL-2.0 with Autoconf-exception-2.0", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxWithExpression));
            var expr = actual as SpdxWithExpression;
            Assert.IsNotNull(expr);
            Assert.AreEqual("Autoconf-exception-2.0", expr.Exception);

            var expr2 = expr.Expression as SpdxLicenseExpression;
            Assert.IsNotNull(expr2);
            Assert.AreEqual("GPL-2.0", expr2.Id);

            Assert.AreEqual("GPL-2.0 WITH Autoconf-exception-2.0", actual.ToString());
        }

        [TestMethod]
        public void TestOrLaterOld()
        {
            var actual = SpdxExpressionParser.Parse(
                "GPL-2.0+", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxLicenseExpression));
            var expr = actual as SpdxLicenseExpression;
            Assert.IsNotNull(expr);
            Assert.AreEqual("GPL-2.0", expr.Id);
            Assert.IsTrue(expr.OrLater);
            Assert.AreEqual("GPL-2.0+", actual.ToString());
        }

        [TestMethod]
        public void TestOrLaterNew()
        {
            var actual = SpdxExpressionParser.Parse(
                "GPL-2.0-or-later", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxLicenseExpression));
            var expr = actual as SpdxLicenseExpression;
            Assert.IsNotNull(expr);
            Assert.AreEqual("GPL-2.0-or-later", expr.Id);

            // YES, the flag is false. Rationale is that "GPL-2.0-or-later" is the official SPDX identifier
            Assert.IsFalse(expr.OrLater);
            Assert.AreEqual("GPL-2.0-or-later", actual.ToString());
        }

        [TestMethod]
        public void TestSimpleLicenseRef()
        {
            const string ThisRef = "LicenseRef-siemens-DOM4J";
            var actual = SpdxExpressionParser.Parse(
                ThisRef, this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxLicenseReference));
            var expr = actual as SpdxLicenseReference;
            Assert.IsNotNull(expr);
            Assert.AreEqual(ThisRef, expr.LicenseRef);

            Assert.AreEqual("LicenseRef-siemens-DOM4J", actual.ToString());
        }

        [TestMethod]
        public void TestComplexExpressions()
        {
            var actual = SpdxExpressionParser.Parse(
                "GPL-2.0 with Autoconf-exception-2.0 and LicenseRef-siemens-DOM4J or Apache-2.0",
                this.IsSpdxIdentifier,
                this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxOrExpression));
            var expr = actual as SpdxOrExpression;
            Assert.IsNotNull(expr);
            Assert.IsInstanceOfType(expr.Left, typeof(SpdxAndExpression));

            Assert.IsInstanceOfType(expr.Right, typeof(SpdxLicenseExpression));
            Assert.AreEqual("Apache-2.0", ((SpdxLicenseExpression)expr.Right).Id);

            var expr2 = expr.Left as SpdxAndExpression;
            Assert.IsNotNull(expr2);
            var left2 = expr2.Left as SpdxWithExpression;
            Assert.IsNotNull(left2);
            Assert.AreEqual("Autoconf-exception-2.0", left2.Exception);
            Assert.IsInstanceOfType(left2.Expression, typeof(SpdxLicenseExpression));
            Assert.AreEqual("GPL-2.0", ((SpdxLicenseExpression)left2.Expression).Id);

            Assert.IsInstanceOfType(expr2.Right, typeof(SpdxExpression));
            Assert.AreEqual("LicenseRef-siemens-DOM4J", ((SpdxLicenseReference)expr2.Right).LicenseRef);

            Assert.AreEqual("GPL-2.0 WITH Autoconf-exception-2.0 AND LicenseRef-siemens-DOM4J OR Apache-2.0", actual.ToString());
        }

        [TestMethod]
        public void TestSimpleScopedExpression()
        {
            const string Expr = "Apache-2.0";
            var actual = SpdxExpressionParser.Parse(
                $"({Expr})", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxScopedExpression));
            var expr = actual as SpdxScopedExpression;
            Assert.IsNotNull(expr);

            var expr2 = expr.Expression as SpdxLicenseExpression;
            Assert.IsNotNull(expr2);
            Assert.AreEqual(Expr, expr2.Id);

            Assert.AreEqual("(Apache-2.0)", actual.ToString());
        }

        [TestMethod]
        public void TestScopedExpressionNoClosingParenthesis()
        {
            try
            {
                SpdxExpressionParser.Parse(
                    "(MIT", this.IsSpdxIdentifier, this.IsSpdxException);
                Assert.Fail("We must not arrive here!");
            }
            catch (SpdxExpressionException spex)
            {
                Assert.AreEqual("Unexpected end of expression.", spex.Message);
            }
        }

        [TestMethod]
        public void TestComplexScopedExpression1()
        {
            var actual = SpdxExpressionParser.Parse(
                "(MIT) or (ISC)", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxOrExpression));
            var expr = actual as SpdxOrExpression;
            Assert.IsNotNull(expr);

            var left = expr.Left as SpdxScopedExpression;
            Assert.IsNotNull(left);
            var right = expr.Right as SpdxScopedExpression;
            Assert.IsNotNull(right);

            Assert.AreEqual("MIT", ((SpdxLicenseExpression)left.Expression).Id);
            Assert.AreEqual("ISC", ((SpdxLicenseExpression)right.Expression).Id);

            Assert.AreEqual("(MIT) OR (ISC)", actual.ToString());
        }

        [TestMethod]
        public void TestComplexScopedExpression2()
        {
            var actual = SpdxExpressionParser.Parse(
                "(MIT or GPL-2.0)", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.AreEqual("(MIT OR GPL-2.0)", actual.ToString());
        }

        [TestMethod]
        public void TestComplexScopedExpression3()
        {
            var actual = SpdxExpressionParser.Parse(
                "(MIT and GPL-2.0)", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.AreEqual("(MIT AND GPL-2.0)", actual.ToString());
        }

        [TestMethod]
        public void TestComplexScopedExpression4()
        {
            var actual = SpdxExpressionParser.Parse(
                "(MIT or GPL-2.0) and ISC", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.AreEqual("(MIT OR GPL-2.0) AND ISC", actual.ToString());
        }

        [TestMethod]
        public void TestComplexScopedExpression5()
        {
            var actual = SpdxExpressionParser.Parse(
                "(MIT or GPL-2.0) and (ISC or MPL-1.0)", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.AreEqual("(MIT OR GPL-2.0) AND (ISC OR MPL-1.0)", actual.ToString());
        }

        [TestMethod]
        public void TestComplexScopedExpression6()
        {
            var actual = SpdxExpressionParser.Parse(
                "(MIT or (GPL-2.0 and ISC))", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsNotNull(actual);
            Assert.AreEqual("(MIT OR (GPL-2.0 AND ISC))", actual.ToString());
        }

        [TestMethod]
        public void TestInvalidExpressionsUnknownLicenseId()
        {
            try
            {
                SpdxExpressionParser.Parse(
                    "XXX-2.0+", this.IsSpdxIdentifier, this.IsSpdxException);
                Assert.Fail("Exception was not caught!");
            }
            catch (SpdxExpressionException ex)
            {
                Assert.AreEqual("Invalid/unknown SPDX license id", ex.Message);
            }

            var actual2 = SpdxExpressionParser.Parse(
                "XXX-2.0+", this.IsSpdxIdentifier, this.IsSpdxException,
                SpdxParsingOptions.AllowUnknownLicenses);
            Assert.IsNotNull(actual2);
            Assert.IsInstanceOfType(actual2, typeof(SpdxLicenseExpression));
            Assert.AreEqual("XXX-2.0", ((SpdxLicenseExpression)actual2).Id);
        }

        [TestMethod]
        public void TestInvalidExpressionsUnknownLicenseId2()
        {
            try
            {
                SpdxExpressionParser.Parse(
                    "GLP-2.0", this.IsSpdxIdentifier, this.IsSpdxException);
                Assert.Fail("Exception was not caught!");
            }
            catch (SpdxExpressionException ex)
            {
                Assert.AreEqual("Unknown token: GLP-2.0", ex.Message);
            }
        }

        [TestMethod]
        public void TestInvalidExpressionsUnknownLicenseId3()
        {
            try
            {
                SpdxExpressionParser.Parse(
                    "GPL_2.0", this.IsSpdxIdentifier, this.IsSpdxException);
                Assert.Fail("Exception was not caught!");
            }
            catch (SpdxExpressionException ex)
            {
                Assert.AreEqual("Invalid characters found", ex.Message);
            }
        }

        [TestMethod]
        public void TestInvalidExpressionsUnknownLicenseException()
        {
            try
            {
                SpdxExpressionParser.Parse(
                    "GPL-2.0 with linking-exception", this.IsSpdxIdentifier, this.IsSpdxException);
                Assert.Fail("Exception was not caught!");
            }
            catch (SpdxExpressionException ex)
            {
                Assert.AreEqual("Unknown token: linking-exception", ex.Message);
            }

            var actual2 = SpdxExpressionParser.Parse(
                "GPL-2.0 with linking-exception",
                this.IsSpdxIdentifier, this.IsSpdxException,
                SpdxParsingOptions.AllowUnknownExceptions);
            Assert.IsInstanceOfType(actual2, typeof(SpdxWithExpression));
            var expr = actual2 as SpdxWithExpression;
            Assert.IsNotNull(expr);
            Assert.AreEqual("linking-exception", expr.Exception);
            Assert.AreEqual("GPL-2.0", ((SpdxLicenseExpression)expr.Expression).Id);
        }

        [TestMethod]
        public void TestInvalidCharactersFound()
        {
            try
            {
                SpdxExpressionParser.Parse(
                    "GPL_2.0", this.IsSpdxIdentifier, this.IsSpdxException);
                Assert.Fail("Exception was not caught!");
            }
            catch (SpdxExpressionException spex)
            {
                Assert.AreEqual("Invalid characters found", spex.Message);
            }
        }

        [TestMethod]
        public void TestOperatorPrecedence()
        {
            var actual = SpdxExpressionParser.Parse(
                "MIT OR Apache-2.0 AND GPL-2.0", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxOrExpression));
            var expr = actual as SpdxOrExpression;
            Assert.IsNotNull(expr);

            Assert.IsInstanceOfType(expr.Left, typeof(SpdxLicenseExpression));
            Assert.IsInstanceOfType(expr.Right, typeof(SpdxAndExpression));

            var left = expr.Left as SpdxLicenseExpression;
            Assert.IsNotNull(left);
            Assert.AreEqual("MIT", left.Id);

            var right = expr.Right as SpdxAndExpression;
            Assert.IsNotNull(right);
            Assert.IsInstanceOfType(right.Left, typeof(SpdxLicenseExpression));
            Assert.IsInstanceOfType(right.Right, typeof(SpdxLicenseExpression));

            var rightLeft = right.Left as SpdxLicenseExpression;
            Assert.IsNotNull(rightLeft);
            Assert.AreEqual("Apache-2.0", rightLeft.Id);

            var rightRight = right.Right as SpdxLicenseExpression;
            Assert.IsNotNull(rightRight);
            Assert.AreEqual("GPL-2.0", rightRight.Id);

            Assert.AreEqual("MIT OR Apache-2.0 AND GPL-2.0", actual.ToString());

        }

        [TestMethod]
        public void TestOperatorPrecedence_Issue7()
        {
            // special test for issue #7 as given by fredjeronimo
            var actual = SpdxExpressionParser.Parse(
                "0BSD OR EPL-1.0 AND CC-BY-NC-1.0", this.IsSpdxIdentifier, this.IsSpdxException);
            Assert.IsInstanceOfType(actual, typeof(SpdxOrExpression));
            var expr = actual as SpdxOrExpression;
            Assert.IsNotNull(expr);
            Assert.IsInstanceOfType(expr.Left, typeof(SpdxLicenseExpression));
            Assert.IsInstanceOfType(expr.Right, typeof(SpdxAndExpression));
            var left = expr.Left as SpdxLicenseExpression;
            Assert.IsNotNull(left);
            Assert.AreEqual("0BSD", left.Id);
            var right = expr.Right as SpdxAndExpression;
            Assert.IsNotNull(right);
            Assert.IsInstanceOfType(right.Left, typeof(SpdxLicenseExpression));
            Assert.IsInstanceOfType(right.Right, typeof(SpdxLicenseExpression));
            var rightLeft = right.Left as SpdxLicenseExpression;
            Assert.IsNotNull(rightLeft);
            Assert.AreEqual("EPL-1.0", rightLeft.Id);
            var rightRight = right.Right as SpdxLicenseExpression;
            Assert.IsNotNull(rightRight);
            Assert.AreEqual("CC-BY-NC-1.0", rightRight.Id);
            Assert.AreEqual("0BSD OR EPL-1.0 AND CC-BY-NC-1.0", actual.ToString());
        }

        [TestMethod]
        public void TestParseIsReentrantWithConcurrentCalls()
        {
            using (var parseAEntered = new AutoResetEvent(false))
            using (var parseBEntered = new AutoResetEvent(false))
            using (var releaseA = new AutoResetEvent(false))
            using (var releaseB = new AutoResetEvent(false))
            {
                var gateA = 0;
                var gateB = 0;

                Func<string, bool> idA = s =>
                {
                    if (Interlocked.Exchange(ref gateA, 1) == 0)
                    {
                        parseAEntered.Set();
                        Assert.IsTrue(releaseA.WaitOne(3000), "Timeout waiting to release parse A callback.");
                    }

                    return s.Equals("mit", StringComparison.InvariantCultureIgnoreCase)
                           || s.Equals("apache-2.0", StringComparison.InvariantCultureIgnoreCase);
                };

                Func<string, bool> idB = s =>
                {
                    if (Interlocked.Exchange(ref gateB, 1) == 0)
                    {
                        parseBEntered.Set();
                        Assert.IsTrue(releaseB.WaitOne(3000), "Timeout waiting to release parse B callback.");
                    }

                    return s.Equals("gpl-2.0", StringComparison.InvariantCultureIgnoreCase)
                           || s.Equals("isc", StringComparison.InvariantCultureIgnoreCase);
                };

                var taskA = Task.Run(() => SpdxExpressionParser.Parse(
                    "MIT AND Apache-2.0",
                    idA,
                    _ => false));

                Assert.IsTrue(parseAEntered.WaitOne(3000), "Parse A did not reach the callback gate.");

                var taskB = Task.Run(() => SpdxExpressionParser.Parse(
                    "GPL-2.0 AND ISC",
                    idB,
                    _ => false));

                Assert.IsTrue(parseBEntered.WaitOne(3000), "Parse B did not reach the callback gate.");

                releaseB.Set();
                releaseA.Set();

                Assert.IsTrue(Task.WaitAll(new Task[] { taskA, taskB }, 3000), "Timed out waiting for concurrent parse tasks.");
                Assert.IsFalse(taskA.IsFaulted, taskA.Exception?.ToString());
                Assert.IsFalse(taskB.IsFaulted, taskB.Exception?.ToString());

                Assert.AreEqual("MIT AND Apache-2.0", taskA.Result.ToString());
                Assert.AreEqual("GPL-2.0 AND ISC", taskB.Result.ToString());
            }
        }
    }
}