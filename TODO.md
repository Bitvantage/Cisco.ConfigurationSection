# TODO
* Make exceptions serializable
* Have some sort of collection of fixups that the user can add stuff to. Call them all on Parse and ToString
* Might be useful to have packages of fixups and somehow bundle them so that the user could specify their platform and code and have them installed automatically
* Would be great to somehow extract the command syntax automatically by just fuzzing the parser
* Add XML comments to the public types and members
* Add code comments where the intent is not obvious
* Ensure variable and method names are descriptive
* Brainstorm a fixup interface before any of the fixup items are built
    * Devices sometimes generate a mangled configuration, such as a command at the wrong indent level
    * The device still accepts the command the normal way, and its real configuration is not affected
    * User supplied code needs a way to hook onto the parser, inspect what is read, and alter it
* Bump the version
