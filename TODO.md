# TODO
* The additional indentations need to be a property of the parent node and not of each of the children
* Need better helper text on the root object than '\<Root\>'
* Option to remove or perhaps not remove '!' and '#' from the configuration section. Perhaps an options class or some sort of parse flags
* When removing a node, return the node's parent
* Make exceptions serializable
* Have some sort of specialized segment type that can hold commands with values like ranges and passwords
    * Would require a section factory
    * The range things still gets a bit awkward as sometimes ranges are multiline... but still it might be fine
    * Might also be interesting to be able to parse out things like interface configurations, but of course, there are lots of different formats... and would want to support some sort of update method?
* Have some sort of collection of fixups that the user can add stuff to. Call them all on Parse and ToString
* Might be useful to have packages of fixups and somehow bundle them so that the user could specify their platform and code and have them installed automatically
* Would be great to somehow extract the command syntax automatically by just fuzzing the parser
* Need TryAdd()
* When adding a ConfigurationSection to another ConfigurationSection, should this automaticly create any parent objects
* End requires some sort of speical handeling. The way it works now does not make much sense
* Add(ConfigurationSection) should return the new ConfigurationSection
* Change the license to MIT
* Migrate to .NET 10 and C# 14
    * Look for anything that could be improved by using C# 14 constructs
    * Use the field keyword to reject invalid values, such as a negative AdditionalIndention, when a node is created
    * Use an extension property for the comment filter that is repeated four times in Compare()
    * Return Line directly from Command when it is a single line, which currently creates a StringReader on every access
    * Replace the compiled LineRegex with a hand written line scanner
* Add XML comments to the public types and members
* Add code comments where the intent is not obvious
* Ensure variable and method names are descriptive
