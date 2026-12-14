/*
 * *
 *  * Copyright 2019 eBay Inc.
 *  *
 *  * Licensed under the Apache License, Version 2.0 (the "License");
 *  * you may not use this file except in compliance with the License.
 *  * You may obtain a copy of the License at
 *  *
 *  *  http://www.apache.org/licenses/LICENSE-2.0
 *  *
 *  * Unless required by applicable law or agreed to in writing, software
 *  * distributed under the License is distributed on an "AS IS" BASIS,
 *  * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 *  * See the License for the specific language governing permissions and
 *  * limitations under the License.
 *  *
 */

using System;
using System.Collections.Generic;
using System.IO;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace eBay.ApiClient.Auth.OAuth2
{
    /*
     * Rejects YAML whose aliases can form a cycle, before YamlStream.Load sees it.
     *
     * YamlDotNet (through at least 18.1.1) recurses without bound in YamlSequenceNode/YamlMappingNode
     * GetHashCode when a self-referencing node is used as a mapping key, e.g. "? &a [*a] : x"
     * (CVE-2026-142212, https://github.com/YamlDotNet/YamlDotNet/issues/1170). The resulting
     * StackOverflowException cannot be caught and terminates the process.
     *
     * A cycle needs an alias to a node that is not complete yet (itself or an ancestor) or not
     * defined yet. Allowing only aliases to completed anchors keeps the node graph acyclic, while
     * ordinary anchor reuse keeps working. This uses the streaming parser, which does not recurse.
     */
    internal static class YamlAliasGuard
    {
        internal static void EnsureNoCyclicAliases(string yaml)
        {
            HashSet<string> completed = new HashSet<string>(StringComparer.Ordinal);
            Stack<string> open = new Stack<string>(); // anchor (or null) per open collection

            Parser parser = new Parser(new StringReader(yaml));
            while (parser.MoveNext())
            {
                ParsingEvent current = parser.Current;

                AnchorAlias alias = current as AnchorAlias;
                if (alias != null)
                {
                    string name = alias.Value.ToString();
                    if (!completed.Contains(name))
                    {
                        throw new YamlException(current.Start, current.End,
                            "Alias *" + name + " refers to an anchor that is not complete at this point; "
                            + "self-referencing or forward aliases are not supported in the credentials file.");
                    }
                    continue;
                }

                if (current is DocumentStart)
                {
                    completed.Clear(); // anchors are scoped to their document
                    continue;
                }

                NodeEvent node = current as NodeEvent;
                string anchor = node == null || node.Anchor.IsEmpty ? null : node.Anchor.ToString();

                if (current is SequenceStart || current is MappingStart)
                {
                    if (anchor != null)
                    {
                        completed.Remove(anchor); // a redefined anchor now refers to this open node
                    }
                    open.Push(anchor);
                }
                else if (current is SequenceEnd || current is MappingEnd)
                {
                    string closed = open.Pop();
                    if (closed != null)
                    {
                        completed.Add(closed);
                    }
                }
                else if (anchor != null)
                {
                    completed.Add(anchor); // anchored scalar
                }
            }
        }
    }
}
