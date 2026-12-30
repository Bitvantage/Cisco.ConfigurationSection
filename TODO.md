# TODO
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
* Add XML comments to the public types and members
* Add code comments where the intent is not obvious
* Ensure variable and method names are descriptive
* Brainstorm a fixup interface before any of the fixup items are built
    * Devices sometimes generate a mangled configuration, such as a command at the wrong indent level
    * The device still accepts the command the normal way, and its real configuration is not affected
    * User supplied code needs a way to hook onto the parser, inspect what is read, and alter it
* Bump the version
