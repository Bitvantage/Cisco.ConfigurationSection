/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino
   
   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Reflection;
using Bitvantage.Cisco;

namespace Test;

public class Tests
{
    [Test]
    public void Add01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        configuration
            .Add("item 6")
            .Add("item 6.1").Parent!
            .Add("item 6.1.1").Parent!.Parent!
            .Add("item 6.2").Parent!
            .Add("item 6.3");

        Assert.That(configuration.ToString(), Is.EqualTo("""
            item 1
             item 1.1
              item 1.1.1
              item 1.1.2
              item 1.1.3
             item 1.2
             item 1.3
              item 1.3.1
              item 1.3.2
             item 1.4
             item 1.5
            banner mod ^
            text
             text
              text
               text
                 text
            ^
            item 2
            item 3
             item 3.1
             item 3.2
            item 4
            item 5
             item 5.1
                item 5.2
                item 5.3
                item 5.4
                item 5.5
            item 6
             item 6.1
             item 6.1.1
            item 6.2
            item 6.3
            end

            """));
    }

    [Test]
    public void Add02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var newSection = new ConfigurationSection();
        newSection.Add("xitem 2");
        newSection.Add("xitem 3")
            .Add("xitem 3.4");

        configuration.Add(newSection);

        Assert.That(
            configuration.ToString(),
            Is.EqualTo("""
                item 1
                 item 1.1
                  item 1.1.1
                  item 1.1.2
                  item 1.1.3
                 item 1.2
                 item 1.3
                  item 1.3.1
                  item 1.3.2
                 item 1.4
                 item 1.5
                banner mod ^
                text
                 text
                  text
                   text
                     text
                ^
                item 2
                item 3
                 item 3.1
                 item 3.2
                item 4
                item 5
                 item 5.1
                    item 5.2
                    item 5.3
                    item 5.4
                    item 5.5
                xitem 2
                xitem 3
                 xitem 3.4
                end

                """));
    }

    [Test]
    public void Add03()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var newSection = new ConfigurationSection();
        newSection.Add("xitem 2");
        newSection.Add("xitem 3")
            .Add("xitem 3.4");

        configuration["item 5"].Add(newSection);

        Assert.That(
            configuration.ToString(),
            Is.EqualTo("""
                item 1
                 item 1.1
                  item 1.1.1
                  item 1.1.2
                  item 1.1.3
                 item 1.2
                 item 1.3
                  item 1.3.1
                  item 1.3.2
                 item 1.4
                 item 1.5
                banner mod ^
                text
                 text
                  text
                   text
                     text
                ^
                item 2
                item 3
                 item 3.1
                 item 3.2
                item 4
                item 5
                 item 5.1
                    item 5.2
                    item 5.3
                    item 5.4
                    item 5.5
                 xitem 2
                 xitem 3
                  xitem 3.4
                end

                """));
    }

    [Test]
    public void AddAfterSelf01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line B"]["Line B.B"].AddAfterSelf("Test 1");
        configuration["Line D"].AddAfterSelf("Test 2");
        configuration["Line D"]["Line D.A"].AddAfterSelf("Test 3");
        configuration["Line D"]["Line D.A"]["Line D.A.A"].AddAfterSelf("Test 4");

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line B
             Line B.B
              Line B.A.A
             Test 1
            Line D
             Line D.A
              Line D.A.A
              Test 4
             Test 3
            Test 2

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void AddAfterSelf02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line B"].AddAfterSelf(ConfigurationSection.Parse(TestData.ConfigurationFragment05));

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line B
             Line B.B
              Line B.A.A
            Line E
             Line E.A
              Line E.A.B
            Line F
             Line F.B
              Line F.A.A
            Line G
             Line G.A
              Line G.A.A
            Line D
             Line D.A
              Line D.A.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void AddBeforeSelf01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line B"]["Line B.B"].AddBeforeSelf("Test 1");
        configuration["Line D"].AddBeforeSelf("Test 2");
        configuration["Line D"]["Line D.A"].AddBeforeSelf("Test 3");
        configuration["Line D"]["Line D.A"]["Line D.A.A"].AddBeforeSelf("Test 4");

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line B
             Test 1
             Line B.B
              Line B.A.A
            Test 2
            Line D
             Test 3
             Line D.A
              Test 4
              Line D.A.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void AddBeforeSelf02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line B"].AddBeforeSelf(ConfigurationSection.Parse(TestData.ConfigurationFragment05));

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line E
             Line E.A
              Line E.A.B
            Line F
             Line F.B
              Line F.A.A
            Line G
             Line G.A
              Line G.A.A
            Line B
             Line B.B
              Line B.A.A
            Line D
             Line D.A
              Line D.A.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void AddFirst01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line B"]["Line B.B"].AddFirst("Test 1");
        configuration["Line D"].AddFirst("Test 2");
        configuration["Line D"]["Line D.A"].AddFirst("Test 3");
        configuration["Line D"]["Line D.A"]["Line D.A.A"].AddFirst("Test 4");

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line B
             Line B.B
              Test 1
              Line B.A.A
            Line D
             Test 2
             Line D.A
              Test 3
              Line D.A.A
               Test 4

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void AddFirst02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line B"].AddFirst(ConfigurationSection.Parse(TestData.ConfigurationFragment05));

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line B
             Line E
              Line E.A
               Line E.A.B
             Line F
              Line F.B
               Line F.A.A
             Line G
              Line G.A
               Line G.A.A
             Line B.B
              Line B.A.A
            Line D
             Line D.A
              Line D.A.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Insert01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment03);

        configuration["Line B"]["Line B.A"].Insert(1, ConfigurationSection.Parse(TestData.ConfigurationFragment05));

        var expected = """
            Line A
             Line A.A
              Line A.A.A
            Line B
             Line B.A
              Line B.A.A
              Line E
               Line E.A
                Line E.A.B
              Line F
               Line F.B
                Line F.A.A
              Line G
               Line G.A
                Line G.A.A
              Line B.A.B
              Line B.A.C
             Line B.B
              Line B.B.A
              Line B.B.B
            Line C
             Line C.A
              Line C.A.A
            Line E
             Line E.A
              Line E.A.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void AddRange01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var newSection = new ConfigurationSection();
        newSection.Add("xitem 2");
        newSection.Add("xitem 3")
            .Add("xitem 3.4");

        configuration.AddRange(newSection.Children());

        Assert.That(
            configuration.ToString(),
            Is.EqualTo("""
                item 1
                 item 1.1
                  item 1.1.1
                  item 1.1.2
                  item 1.1.3
                 item 1.2
                 item 1.3
                  item 1.3.1
                  item 1.3.2
                 item 1.4
                 item 1.5
                banner mod ^
                text
                 text
                  text
                   text
                     text
                ^
                item 2
                item 3
                 item 3.1
                 item 3.2
                item 4
                item 5
                 item 5.1
                    item 5.2
                    item 5.3
                    item 5.4
                    item 5.5
                xitem 2
                xitem 3
                 xitem 3.4
                end

                """));
    }

    [Test]
    public void Ancestors01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        Assert.That(configuration[0].Ancestors(), Is.Empty);
        Assert.That(configuration[0].AncestorsAndSelf(), Is.EqualTo(new[] { configuration[0] }));

        Assert.That(configuration[0][0].Ancestors(), Is.EqualTo(new[] { configuration[0] }));
        Assert.That(configuration[0][0].AncestorsAndSelf(), Is.EqualTo(new[] { configuration[0], configuration[0][0] }));

        Assert.That(configuration[0][0][0].Ancestors(), Is.EqualTo(new[] { configuration[0], configuration[0][0] }));
        Assert.That(configuration[0][0][0].AncestorsAndSelf(), Is.EqualTo(new[] { configuration[0], configuration[0][0], configuration[0][0][0] }));
    }

    [Test]
    public void Banner01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment02);

        Assert.That(configuration.Children().Count(), Is.EqualTo(4));

        Assert.That(
            configuration[0].Line,
            Is.EqualTo(
                """
                banner test1 ^
                line 1
                line 2
                 line 3^
                """));

        Assert.That(
            configuration[1].Line,
            Is.EqualTo(
                """
                banner test2 X
                line 1
                line 2X
                """));

        Assert.That(
            configuration[2].Line,
            Is.EqualTo(
                """
                banner test3 X
                line 1
                line 2
                X
                """));


        Assert.That(
            configuration[3].Line,
            Is.EqualTo(
                """
                banner test4 ^Cfasfasfasdf
                line 1
                ^C
                """));
    }

    [Test]
    public void Banner02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment02);

        Assert.That(configuration[0].Path, Is.EqualTo(@"\banner test1 ^"));
    }

    [Test]
    public void BaseCommand01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        Assert.That(configuration[0][0][2].BaseCommand.Line, Is.EqualTo("item 1"));
    }

    [Test]
    public void ChildrenAndSelf01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        var resultLines = configuration
            .ChildrenAndSelf()
            .Select(item => item.ToString())
            .ToList();

        var results = string.Concat(resultLines);

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line B
             Line B.B
              Line B.A.A
            Line D
             Line D.A
              Line D.A.A
            Line A
             Line A.A
              Line A.A.B
            Line B
             Line B.B
              Line B.A.A
            Line D
             Line D.A
              Line D.A.A

            """;

        Assert.That(resultLines.Count, Is.EqualTo(4));
        Assert.That(results, Is.EqualTo(expected));
    }

    [Test]
    public void Command01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment02);

        Assert.That(configuration[0].Command, Is.EqualTo("banner test1 ^"));
    }


    [Test]
    public void Contains01()
    {
        Assert.That(ConfigurationSection.Parse(TestData.ConfigurationFragment04).Contains("Line B"), Is.True);
    }

    [Test]
    public void Contains02()
    {
        Assert.That(ConfigurationSection.Parse(TestData.ConfigurationFragment04).Contains("Line B", "Line B.B", "Line B.A.A"), Is.True);
    }

    [Test]
    public void Depth01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        Assert.That(configuration.Depth, Is.EqualTo(0));
        Assert.That(configuration[0].Depth, Is.EqualTo(1));
        Assert.That(configuration[0][0].Depth, Is.EqualTo(2));
        Assert.That(configuration[0][0][0].Depth, Is.EqualTo(3));
    }

    [Test]
    public void Find01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var find = configuration.Find("item 5", "item 5.1", "item 5.5");

        Assert.That(find.Length, Is.EqualTo(1));
        Assert.That(find[0].Command, Is.EqualTo("item 5.5"));
    }

    [Test]
    public void Find02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var find = configuration.Find("item 5", "item 5.X", "item 5.5");

        Assert.That(find.Length, Is.EqualTo(0));
    }

    [Test]
    public void First01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        Assert.That(configuration["Line B"]["Line B.B"].Single().Command, Is.EqualTo("Line B.A.A"));
        Assert.That(configuration["Line D"].First().Command, Is.EqualTo("Line D.A"));
        Assert.That(configuration["Line D"]["Line D.A"].First().Command, Is.EqualTo("Line D.A.A"));
        Assert.Throws<InvalidOperationException>(() => _ = configuration["Line D"]["Line D.A"]["Line D.A.A"].First().Command);
    }

    [Test]
    public void Index01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        Assert.That(configuration[0].Command, Is.EqualTo("item 1"));
        Assert.That(configuration[1].Command, Is.EqualTo("banner mod ^"));
        Assert.That(configuration[2].Command, Is.EqualTo("item 2"));
        Assert.That(configuration[3].Command, Is.EqualTo("item 3"));
        Assert.That(configuration[4].Command, Is.EqualTo("item 4"));
    }

    [Test]
    public void Index02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        Assert.That(configuration["item 1"].Command, Is.EqualTo("item 1"));
        Assert.That(configuration["banner mod ^"].Command, Is.EqualTo("banner mod ^"));
        Assert.That(configuration["item 2"].Command, Is.EqualTo("item 2"));
        Assert.That(configuration["item 3"].Command, Is.EqualTo("item 3"));
        Assert.That(configuration["item 4"].Command, Is.EqualTo("item 4"));

        Assert.That(configuration["item 1"]["item 1.1"]["item 1.1.2"].Command, Is.EqualTo("item 1.1.2"));

        Assert.That(configuration["ITEM 1", StringComparison.CurrentCultureIgnoreCase].Command, Is.EqualTo("item 1"));

        Assert.Throws<KeyNotFoundException>(() =>
        {
            var missingSection = configuration["DOES NOT EXIST"];
        });
    }

    [Test]
    public void Indexer01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var command = configuration["item 1"]["item 1.3"].Command;

        Assert.That(command, Is.EqualTo("item 1.3"));
    }

    [Test]
    public void Indexer2()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        Assert.Throws<KeyNotFoundException>(() => { _ = configuration["Missing Key"]; });
    }

    [Test]
    public void Json01()
    {
        var configuration = ConfigurationSection.Parse("""
            No Line
            First Line
             Second Line
             Third Line
              Forth Line
            Fifth Line
            """);

        var jsonArray = configuration.AsJson();

        var expectedJson = """
            [
              "No Line",
              {
                "First Line": [
                  "Second Line",
                  {
                    "Third Line": [
                      "Forth Line"
                    ]
                  }
                ]
              },
              "Fifth Line"
            ]
            """;

        Assert.That(jsonArray.ToString(), Is.EqualTo(expectedJson));
    }

    [Test]
    public void Json02()
    {
        var configuration = ConfigurationSection.Parse("""
            Single Line
            """);

        var jsonArray = configuration.AsJson();

        var expectedJson = """
            [
              "Single Line"
            ]
            """;

        Assert.That(jsonArray.ToString(), Is.EqualTo(expectedJson));
    }

    [Test]
    public void Json03()
    {
        var configuration = ConfigurationSection.Parse(string.Empty);

        var jsonArray = configuration.AsJson();

        var expectedJson = """
            []
            """;

        Assert.That(jsonArray.ToString(), Is.EqualTo(expectedJson));
    }

    [Test]
    public void Json04()
    {
        var configuration = ConfigurationSection.Parse(TestData.RouterConfiguration01);

        var jsonArray = configuration.AsJson();

        var expectedJson = """
            [
              "!",
              "! Last configuration change at 01:15:54 UTC Thu Jun 13 2024 by admin",
              "!",
              "version 15.2",
              "service timestamps debug datetime msec",
              "service timestamps log datetime msec",
              "service password-encryption",
              "service compress-config",
              "!",
              "hostname switch02",
              "!",
              "boot-start-marker",
              "boot-end-marker",
              "!",
              "!",
              "enable password 7 105E080A16001D1908",
              "!",
              "username admin privilege 15 password 7 03145A1815182E5E4A",
              "aaa new-model",
              "!",
              "!",
              "aaa authentication login console local",
              "aaa authorization console",
              "aaa authorization exec default local",
              "aaa authorization exec console if-authenticated",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "aaa session-id common",
              "!",
              "!",
              "!",
              "dot1x system-auth-control",
              "!",
              {
                "class-map type control subscriber match-all DOT1X": [
                  "match method dot1x"
                ]
              },
              "!",
              {
                "class-map type control subscriber match-all DOT1X_FAILED": [
                  "match method dot1x",
                  "match result-type method dot1x authoritative"
                ]
              },
              "!",
              {
                "class-map type control subscriber match-all DOT1X_NO_RESP": [
                  "match method dot1x",
                  "match result-type method dot1x agent-not-found"
                ]
              },
              "!",
              {
                "class-map type control subscriber match-all MAB": [
                  "match method mab"
                ]
              },
              "!",
              {
                "class-map type control subscriber match-all MAB_FAILED": [
                  "match method mab",
                  "match result-type method mab authoritative"
                ]
              },
              "!",
              {
                "policy-map type control subscriber TEST4": [
                  {
                    "event session-started match-all": [
                      {
                        "10 class always do-until-failure": [
                          "10 authenticate using dot1x priority 10",
                          "20 authenticate using mab priority 20"
                        ]
                      }
                    ]
                  },
                  {
                    "event authentication-failure match-first": [
                      {
                        "10 class DOT1X_FAILED do-until-failure": [
                          "10 terminate dot1x"
                        ]
                      },
                      {
                        "20 class MAB_FAILED do-until-failure": [
                          "10 terminate mab",
                          "20 authenticate using dot1x priority 10"
                        ]
                      },
                      {
                        "30 class DOT1X_NO_RESP do-until-failure": [
                          "10 terminate dot1x",
                          "20 authentication-restart 60"
                        ]
                      },
                      {
                        "40 class always do-until-failure": [
                          "10 terminate mab",
                          "20 terminate dot1x",
                          "30 authentication-restart 60"
                        ]
                      }
                    ]
                  },
                  {
                    "event agent-found match-all": [
                      {
                        "10 class always do-until-failure": [
                          "10 terminate mab",
                          "20 authenticate using dot1x priority 10"
                        ]
                      }
                    ]
                  },
                  {
                    "event authentication-success match-all": [
                      {
                        "10 class always do-until-failure": [
                          "10 activate service-template DEFAULT_LINKSEC_POLICY_SHOULD_SECURE"
                        ]
                      }
                    ]
                  }
                ]
              },
              "!",
              "!",
              "!",
              "vtp domain test",
              "vtp mode off",
              "!",
              "!",
              "!",
              "ip cef",
              "no ipv6 cef",
              "!",
              "!",
              "!",
              "spanning-tree mode rapid-pvst",
              "spanning-tree extend system-id",
              "!",
              "!",
              {
                "vlan 20": [
                  "name multipoint"
                ]
              },
              "!",
              {
                "vlan 99": [
                  "name test"
                ]
              },
              "!",
              "vlan 123",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              {
                "interface Loopback100": [
                  "ip address 10.255.255.2 255.255.255.255",
                  "ip ospf 100 area 1"
                ]
              },
              "!",
              {
                "interface Port-channel1": [
                  "description test"
                ]
              },
              "!",
              {
                "interface GigabitEthernet0/0": [
                  "description switch02:Gi0/0",
                  "no switchport",
                  "ip address 10.255.0.1 255.255.255.254",
                  "ip address 10.255.99.2 255.255.255.254",
                  "ip address 10.255.99.3 255.255.255.254",
                  "ip address 10.255.99.4 255.255.255.254",
                  "ip ospf message-digest-key 1 md5 7 12090404011C03162E",
                  "ip ospf network point-to-point",
                  "ip ospf 100 area 1",
                  "negotiation auto"
                ]
              },
              "!",
              {
                "interface GigabitEthernet0/1": [
                  "description switch03:Gi0/1",
                  "no switchport",
                  "ip address 10.255.0.4 255.255.255.254",
                  "ip ospf message-digest-key 1 md5 7 105E080A16001D1908",
                  "ip ospf network point-to-point",
                  "ip ospf 100 area 1",
                  "negotiation auto"
                ]
              },
              "!",
              {
                "interface GigabitEthernet0/2": [
                  "description switch04:Gi0/1",
                  "no switchport",
                  "ip address 10.255.0.8 255.255.255.254",
                  "ip ospf message-digest-key 1 md5 7 051B071C325B411B1D",
                  "ip ospf network point-to-point",
                  "ip ospf 100 area 1",
                  "negotiation auto"
                ]
              },
              "!",
              {
                "interface GigabitEthernet0/3": [
                  "negotiation auto"
                ]
              },
              "!",
              {
                "interface GigabitEthernet1/0": [
                  "switchport access vlan 123",
                  "switchport mode access",
                  "negotiation auto"
                ]
              },
              "!",
              {
                "interface GigabitEthernet1/1": [
                  "negotiation auto"
                ]
              },
              "!",
              {
                "interface GigabitEthernet1/2": [
                  "switchport access vlan 20",
                  "negotiation auto"
                ]
              },
              "!",
              {
                "interface GigabitEthernet1/3": [
                  "description management",
                  "no switchport",
                  "ip address dhcp hostname switch01",
                  "negotiation auto",
                  "no cdp enable"
                ]
              },
              "!",
              {
                "interface Vlan20": [
                  "ip address 10.255.20.2 255.255.255.0",
                  "ip ospf message-digest-key 1 md5 7 12090404011C03162E",
                  "ip ospf 100 area 1"
                ]
              },
              "!",
              {
                "router ospf 100": [
                  "router-id 10.255.255.2",
                  "area 1 authentication message-digest",
                  "passive-interface default",
                  "no passive-interface GigabitEthernet0/0",
                  "no passive-interface GigabitEthernet0/1",
                  "no passive-interface GigabitEthernet0/2",
                  "no passive-interface GigabitEthernet0/3",
                  "no passive-interface Vlan20"
                ]
              },
              "!",
              "ip forward-protocol nd",
              "!",
              "ip http server",
              "ip http secure-server",
              "!",
              "ip ssh server algorithm encryption aes128-ctr aes192-ctr aes256-ctr",
              "ip ssh client algorithm encryption aes128-ctr aes192-ctr aes256-ctr",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "!",
              "control-plane",
              "!",
              "banner exec ^CC\r\n**************************************************************************\r\n*                          WELCOME TO Acme                               *\r\n*                                                                        *\r\n*       Authorized Access Only - All activities are monitored            *\r\n*                                                                        *\r\n*        Unauthorized access will be prosecuted to the fullest           *\r\n*                      extent of the law.                                *\r\n*                                                                        *\r\n*            For support, contact IT Support at:                         *\r\n*                Email: support@acme.com                                 *\r\n*                Phone: \u002B1 (800) 555-1234                                *\r\n*                                                                        *\r\n**************************************************************************\r\n^C",
              "banner incoming ^CC\r\n**************************************************************************\r\n*                          ACME CORPORATION                              *\r\n*                                                                        *\r\n*          You are accessing a restricted network device.                *\r\n*                                                                        *\r\n*            Unauthorized access is strictly prohibited.                 *\r\n*        All activities are logged and monitored for security.           *\r\n*                                                                        *\r\n*          For assistance, contact IT Support at:                        *\r\n*               Email: support@acme.com                                  *\r\n*               Phone: \u002B1 (800) 555-1234                                 *\r\n*                                                                        *\r\n**************************************************************************\r\n^C",
              "!",
              {
                "line con 0": [
                  "login authentication console"
                ]
              },
              "line aux 0",
              {
                "line vty 0 4": [
                  "exec-timeout 0 0",
                  "transport input ssh",
                  "transport output none"
                ]
              },
              "!",
              "!",
              "end"
            ]
            """;

        // banner line endings are escaped in the expected JSON and follow the platform
        if (Environment.NewLine == "\n")
            expectedJson = expectedJson.Replace(@"\r\n", @"\n");

        Assert.That(jsonArray.ToString(), Is.EqualTo(expectedJson));
    }

    [Test]
    public void Line01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment02);

        Assert.That(configuration[0].Line, Is.EqualTo("banner test1 ^\nline 1\nline 2\n line 3^".Replace("\n", Environment.NewLine)));
    }

    [Test]
    public void Match01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var matches = configuration.Match("^item .*", "", @"\.2$");

        Assert.That(matches[0].Section.Command, Is.EqualTo("item 1.1.2"));
        Assert.That(matches[0].Match.Value == ".2");

        Assert.That(matches[1].Section.Command, Is.EqualTo("item 1.3.2"));
        Assert.That(matches[1].Match.Value == ".2");

        Assert.That(matches[2].Section.Command, Is.EqualTo("item 5.2"));
        Assert.That(matches[2].Match.Value == ".2");
    }

    [Test]
    public void MatchTest02()
    {
        var section = ConfigurationSection.Parse(TestData.RouterConfiguration01);

        var sectionMatches = section.Match(@"^interface (?<interface>GigabitEthernet\d+/\d+)$", @"^ip address (?<address>\d+\.\d+\.\d+\.\d+) (?<mask>\d+\.\d+\.\d+\.\d+)$");

        Assert.That(sectionMatches.Length, Is.EqualTo(6));

        Assert.That(sectionMatches[0].Section!.Command, Is.EqualTo("ip address 10.255.0.1 255.255.255.254"));
        Assert.That(sectionMatches[0].Match!.Groups["address"].Value, Is.EqualTo("10.255.0.1"));

        Assert.That(sectionMatches[1].Section!.Command, Is.EqualTo("ip address 10.255.99.2 255.255.255.254"));
        Assert.That(sectionMatches[1].Match!.Groups["address"].Value, Is.EqualTo("10.255.99.2"));

        Assert.That(sectionMatches[2].Section!.Command, Is.EqualTo("ip address 10.255.99.3 255.255.255.254"));
        Assert.That(sectionMatches[2].Match!.Groups["address"].Value, Is.EqualTo("10.255.99.3"));

        Assert.That(sectionMatches[3].Section!.Command, Is.EqualTo("ip address 10.255.99.4 255.255.255.254"));
        Assert.That(sectionMatches[3].Match!.Groups["address"].Value, Is.EqualTo("10.255.99.4"));

        Assert.That(sectionMatches[4].Section!.Command, Is.EqualTo("ip address 10.255.0.4 255.255.255.254"));
        Assert.That(sectionMatches[4].Match!.Groups["address"].Value, Is.EqualTo("10.255.0.4"));

        Assert.That(sectionMatches[5].Section!.Command, Is.EqualTo("ip address 10.255.0.8 255.255.255.254"));
        Assert.That(sectionMatches[5].Match!.Groups["address"].Value, Is.EqualTo("10.255.0.8"));
    }


    [Test]
    public void Next01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment03);

        Assert.That(configuration["Line B"]["Line B.A"].Next().Command, Is.EqualTo("Line B.B"));
        Assert.That(configuration["Line C"].Next().Command, Is.EqualTo("Line E"));
        Assert.That(configuration["Line B"]["Line B.A"]["Line B.A.A"].Next().Command, Is.EqualTo("Line B.A.B"));
        Assert.Throws<IndexOutOfRangeException>(() => _ = configuration["Line C"]["Line C.A"].Next());
    }

    [Test]
    public void NextOrDefault01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment03);

        Assert.That(configuration["Line B"]["Line B.A"].NextOrDefault().Command, Is.EqualTo("Line B.B"));
        Assert.That(configuration["Line C"].NextOrDefault().Command, Is.EqualTo("Line E"));
        Assert.That(configuration["Line B"]["Line B.A"]["Line B.A.A"].NextOrDefault().Command, Is.EqualTo("Line B.A.B"));
        Assert.That(configuration["Line C"]["Line C.A"].NextOrDefault(), Is.Null);
    }

    [Test]
    public void ParseTest01()
    {
        var section = ConfigurationSection.Parse(TestData.RouterConfiguration01);

        Assert.That(section.Descendants().Count(), Is.EqualTo(222));

        
        // the ^C delimiter cannot be typed, so it is written as another character, without the C that was added when the banner was pasted
        Assert.That(section.ToString(), Is.EqualTo(TestData.RouterConfiguration01.Replace("^CC", "^").Replace("^C", "^") + Environment.NewLine));
    }

    [Test(Description = "Blank leading lines are ignored")]
    public void ParseTest02()
    {
        var section = ConfigurationSection.Parse("""
        
        Current configuration : 6958 bytes
        !
        ! Last configuration change at 13:04:33 UTC Mon Apr 21 2025 by admin
        !
        version 15.2

        """);

        Assert.That(section.Descendants().Count(), Is.EqualTo(4));
        Assert.That(section.Descendants().Single(item => !item.Command.StartsWith("!")).Command, Is.EqualTo("version 15.2"));
    }
    [Test]
    public void Path01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var path = configuration[0][0][2].Path;

        Assert.That(path, Is.EqualTo(@"\item 1\item 1.1\item 1.1.3"));
    }

    [Test]
    public void Previous01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment03);

        Assert.That(configuration["Line B"]["Line B.B"].Previous().Command, Is.EqualTo("Line B.A"));
        Assert.That(configuration["Line E"].Previous().Command, Is.EqualTo("Line C"));
        Assert.That(configuration["Line B"]["Line B.A"]["Line B.A.B"].Previous().Command, Is.EqualTo("Line B.A.A"));
        Assert.Throws<IndexOutOfRangeException>(() => _ = configuration["Line C"]["Line C.A"].Previous());
    }

    [Test]
    public void PreviousOrDefault01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment03);

        Assert.That(configuration["Line B"]["Line B.B"].PreviousOrDefault().Command, Is.EqualTo("Line B.A"));
        Assert.That(configuration["Line E"].PreviousOrDefault().Command, Is.EqualTo("Line C"));
        Assert.That(configuration["Line B"]["Line B.A"]["Line B.A.B"].PreviousOrDefault().Command, Is.EqualTo("Line B.A.A"));
        Assert.That(configuration["Line C"]["Line C.A"].PreviousOrDefault(), Is.Null);
    }

    [Test]
    public void Remove01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line A"].Remove("Line A.A");
        configuration.Remove("Line B");
        configuration["Line D"]["Line D.A"].Remove("Line D.A.A");

        Assert.Throws<KeyNotFoundException>(() => configuration["Line D"]["Line D.A"].Remove("Line D.A.A"));

        var expected = """
            Line A
            Line D
             Line D.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Replace01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration[1][0].Replace("Test XXXX");

        Assert.That(configuration[1][0].Command, Is.EqualTo("Test XXXX"));
    }

    [Test]
    public void Replace02()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        configuration["Line B"]["Line B.B"].Replace("Line X.X", true);

        var expected = """
            Line A
             Line A.A
              Line A.A.B
            Line B
             Line X.X
              Line B.A.A
            Line D
             Line D.A
              Line D.A.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Search01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var search = configuration.Search("^item", "", @"\.2$");

        Assert.That(search[0].Command, Is.EqualTo("item 1.1.2"));
        Assert.That(search[1].Command, Is.EqualTo("item 1.3.2"));
        Assert.That(search[2].Command, Is.EqualTo("item 5.2"));
    }

    [SetUp]
    public void Setup()
    {
    }

    [Test]
    public void ToStringEqualsOriginal()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment01);

        var stringValue = configuration.ToString();

        Assert.That(TestData.ConfigurationFragment01, Is.EqualTo(stringValue));
    }

    [Test]
    public void TryGet01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        ConfigurationSection? section;
        Assert.That(configuration["Line A"].TryGet("Line A.A", out section), Is.True);
        Assert.That(section.Command, Is.EqualTo("Line A.A"));

        Assert.That(configuration.TryGet("Line B", out section), Is.True);
        Assert.That(section.Command, Is.EqualTo("Line B"));

        Assert.That(configuration["Line D"]["Line D.A"].TryGet("Line D.A.A", out section), Is.True);
        Assert.That(section.Command, Is.EqualTo("Line D.A.A"));

        Assert.That(configuration["Line D"]["Line D.A"].TryGet("Line D.A.Z", out section), Is.False);
    }

    [Test]
    public void TryRemove01()
    {
        var configuration = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        Assert.That(configuration["Line A"].TryRemove("Line A.A"), Is.True);
        Assert.That(configuration.TryRemove("Line B"), Is.True);
        Assert.That(configuration["Line D"]["Line D.A"].TryRemove("Line D.A.A"), Is.True);

        Assert.That(configuration["Line D"]["Line D.A"].TryRemove("Line D.A.A"), Is.False);

        var expected = """
            Line A
            Line D
             Line D.A

            """;

        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Compare01()
    {
        var first = ConfigurationSection.Parse(TestData.ConfigurationFragment03);
        var second = ConfigurationSection.Parse(TestData.ConfigurationFragment04);

        var mergeResult = ConfigurationSection.Compare(first, second);

        var expected = """
            Line A
             Line A.A
              Line A.A.A
              Line A.A.B
            Line B
             Line B.A
              Line B.A.A
              Line B.A.B
              Line B.A.C
             Line B.B
              Line B.B.A
              Line B.B.B
              Line B.A.A
            Line D
             Line D.A
              Line D.A.A
            Line C
             Line C.A
              Line C.A.A
            Line E
             Line E.A
              Line E.A.A

            """;

        Assert.That(mergeResult.Merged.Section.ToString(), Is.EqualTo(expected));

        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line A"]], Is.EqualTo(SectionMembership.First | SectionMembership.Second));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line A"]["Line A.A"]], Is.EqualTo(SectionMembership.First | SectionMembership.Second));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line A"]["Line A.A"]["Line A.A.A"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line A"]["Line A.A"]["Line A.A.B"]], Is.EqualTo(SectionMembership.Second));
        
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]], Is.EqualTo(SectionMembership.First | SectionMembership.Second));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.A"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.A"]["Line B.A.A"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.A"]["Line B.A.B"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.A"]["Line B.A.C"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.B"]], Is.EqualTo(SectionMembership.First | SectionMembership.Second));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.B"]["Line B.B.A"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.B"]["Line B.B.B"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line B"]["Line B.B"]["Line B.A.A"]], Is.EqualTo(SectionMembership.Second));

        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line D"]], Is.EqualTo(SectionMembership.Second));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line D"]["Line D.A"]], Is.EqualTo(SectionMembership.Second));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line D"]["Line D.A"]["Line D.A.A"]], Is.EqualTo(SectionMembership.Second));

        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line C"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line C"]["Line C.A"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line C"]["Line C.A"]["Line C.A.A"]], Is.EqualTo(SectionMembership.First));

        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line E"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line E"]["Line E.A"]], Is.EqualTo(SectionMembership.First));
        Assert.That(mergeResult.Merged.SectionMatch[mergeResult.Merged.Section["Line E"]["Line E.A"]["Line E.A.A"]], Is.EqualTo(SectionMembership.First));
    }

    [Test]
    public void ComparePatch01()
    {
        var first = ConfigurationSection.Parse("""
            1.1
            2.1
             3.1
              4.1
              4.2
               5.1
                6.1
                6.2
            3.1
             3.1.1
            """);

        var second = ConfigurationSection.Parse("""
            1.1
             2.1
             2.2
             2.3
            3.1
             3.1.2
            """);

        var comparisionResult = ConfigurationSection.Compare(first, second);

        var patch = comparisionResult.Patch();

        Assert.That(patch.Section.ToString(), Is.EqualTo("""
        3.1
         no 3.1.1
        2.1
         3.1
          4.2
           5.1
            no 6.2
            no 6.1
           no 5.1
          no 4.2
          no 4.1
         no 3.1
        no 2.1
        1.1
         2.1
         2.2
         2.3
        3.1
         3.1.2
        
        """));
    }

    [Test]
    public void ComparePatch02()
    {
        var first = ConfigurationSection.Parse("""
            X
             X.10
             X.20
             X.30
            Y
             Y.10
             Y.20
             Y.30
            Z
             no Z.10
            """);

        var second = ConfigurationSection.Parse("""
            W
             W.10
             W.20
             W.30
            X
             X.30
            Y
             Y.10
             Y.15
            
            """);

        var comparisionResult = ConfigurationSection.Compare(first, second);

        var patch = comparisionResult.Patch();

        Assert.That(patch.Section.ToString(), Is.EqualTo("""
            Z
             Z.10
            no Z
            Y
             no Y.30
             no Y.20
            X
             no X.20
             no X.10
            Y
             Y.15
            W
             W.10
             W.20
             W.30
            
            """));
    }

    [Test]
    public void CompareUniqueToFirst01()
    {
        var first = ConfigurationSection.Parse("""
            X
             X.10
             X.20
             X.30
            Y
             Y.10
             Y.20
             Y.30
            Z
             no Z.10
            """);

        var second = ConfigurationSection.Parse("""
            W
             W.10
             W.20
             W.30
            X
             X.30
            Y
             Y.10
             Y.15

            """);

        var comparisionResult = ConfigurationSection.Compare(first, second);

        var uniqueToFirst = comparisionResult.UniqueToFirst();

        Assert.That(uniqueToFirst.Section.ToString(), Is.EqualTo("""
            X
             X.10
             X.20
            Y
             Y.20
             Y.30
            Z
             no Z.10
            
            """));
    }

    [Test]
    public void CompareUniqueToSecond01()
    {
        var first = ConfigurationSection.Parse("""
            X
             X.10
             X.20
             X.30
            Y
             Y.10
             Y.20
             Y.30
            Z
             no Z.10
            """);

        var second = ConfigurationSection.Parse("""
            W
             W.10
             W.20
             W.30
            X
             X.30
            Y
             Y.10
             Y.15

            """);

        var comparisionResult = ConfigurationSection.Compare(first, second);

        var uniqueToSecond = comparisionResult.UniqueToSecond();

        Assert.That(uniqueToSecond.Section.ToString(), Is.EqualTo("""
            Y
             Y.15
            W
             W.10
             W.20
             W.30
            
            """));
    }

    [Test]
    public void CompareDifferences01()
    {
        var first = ConfigurationSection.Parse("""
            X
             X.10
             X.20
             X.30
            Y
             Y.10
             Y.20
             Y.30
            Z
             no Z.10
            """);

        var second = ConfigurationSection.Parse("""
            W
             W.10
             W.20
             W.30
            X
             X.30
            Y
             Y.10
             Y.15

            """);

        var comparisionResult = ConfigurationSection.Compare(first, second);

        var differences = comparisionResult.Differences();

        Assert.That(differences.Section.ToString(), Is.EqualTo("""
            X
             X.10
             X.20
            Y
             Y.15
             Y.20
             Y.30
            Z
             no Z.10
            W
             W.10
             W.20
             W.30
            
            """));
    }

    [Test(Description = "The raw end of text character is ignored by culture sensitive comparisons")]
    public void Banner03()
    {
        var configuration = ConfigurationSection.Parse("banner motd \u0003\nline 1\nline 2\n\u0003\nhostname x\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "banner motd \u0003", "hostname x" }));
        Assert.That(configuration[0].Line, Does.Contain("line 2"));
    }

    [TestCase("banner motd")]
    [TestCase("banner motd ")]
    public void Banner04(string banner)
    {
        var configuration = ConfigurationSection.Parse($"{banner}\nhostname x\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "banner motd", "hostname x" }));
    }

    [Test(Description = "More than one space before the delimiter")]
    public void Banner05()
    {
        var configuration = ConfigurationSection.Parse("banner motd  ^C\nline 1\n^C\nhostname x\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "banner motd  ^C", "hostname x" }));
    }

    [TestCase("banner motd ^CNo access^C")]
    [TestCase("banner motd #Welcome#")]
    public void Banner06(string banner)
    {
        var configuration = ConfigurationSection.Parse($"hostname x\n{banner}\ninterface Gi0/1\n shutdown\nend\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "hostname x", banner, "interface Gi0/1", "end" }));
        Assert.That(configuration.Contains("interface Gi0/1", "shutdown"), Is.True);
    }

    [Test(Description = "Indented lines that directly follow a banner are kept")]
    public void Banner07()
    {
        var configuration = ConfigurationSection.Parse("banner motd ^\nline 1\n^\n child\nhostname x\n");

        Assert.That(configuration.Descendants().Select(item => item.Command), Is.EqualTo(new[] { "banner motd ^", "child", "hostname x" }));
    }

    [Test(Description = "Nothing is lost when a banner is never closed")]
    public void Banner08()
    {
        var configuration = ConfigurationSection.Parse("hostname x\nbanner motd ^C\nline 1\ninterface Gi0/1\n shutdown\nend\n");

        Assert.That(configuration.Descendants().Select(item => item.Command), Is.EqualTo(new[] { "hostname x", "banner motd ^C", "line 1", "interface Gi0/1", "shutdown", "end" }));
    }

    [Test(Description = "A ^ delimiter followed by text that starts with a C")]
    public void Banner09()
    {
        var configuration = ConfigurationSection.Parse("banner motd ^Company\nline 1\n^\nhostname x\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "banner motd ^Company", "hostname x" }));
    }

    [Test(Description = "Tabs and trailing spaces inside of a banner are kept")]
    public void Banner10()
    {
        var configuration = ConfigurationSection.Parse("banner motd ^\n\tline 1\nline 2   \n^  \nhostname x\n");

        Assert.That(configuration[0].Line, Is.EqualTo("banner motd ^\n\tline 1\nline 2   \n^".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The line endings of the source do not affect banners")]
    public void Banner11()
    {
        var windows = ConfigurationSection.Parse("banner motd ^\r\nline 1\r\n^\r\nhostname x\r\n");
        var unix = ConfigurationSection.Parse("banner motd ^\nline 1\n^\nhostname x\n");

        var built = new ConfigurationSection();
        built.Add("banner motd ^\nline 1\n^");
        built.Add("hostname x");

        Assert.That(windows.ToString(), Is.EqualTo("banner motd ^\nline 1\n^\nhostname x\n".Replace("\n", Environment.NewLine)));
        Assert.That(unix.ToString(), Is.EqualTo(windows.ToString()));
        Assert.That(built.ToString(), Is.EqualTo(windows.ToString()));
        Assert.That(ConfigurationSection.Compare(windows, unix).Differences().Section, Is.Empty);
    }

    [Test(Description = "Terminal captures can contain more than one carriage return per line")]
    public void ParseLineEndings01()
    {
        var configuration = ConfigurationSection.Parse("interface Gi0/1\r\r\n shutdown\r\r\n\r\r\nend\r\r\nswitch#\r\r\n");

        Assert.That(configuration.Descendants().Select(item => item.Line), Is.EqualTo(new[] { "interface Gi0/1", "shutdown", "end" }));
    }

    [Test(Description = "show running-config prints a blank line between the header lines")]
    public void ParseHeader01()
    {
        var configuration = ConfigurationSection.Parse("Building configuration...\n\nCurrent configuration : 6958 bytes\n!\nversion 15.2\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "!", "version 15.2" }));
    }

    [TestCase("Using 1234 out of 524288 bytes")]
    [TestCase("Using 1234 out of 524288 bytes, uncompressed size = 5678 bytes")]
    [TestCase("Building configuration...\n\nCurrent configuration with default configurations exposed : 6958 bytes")]
    public void ParseHeader02(string header)
    {
        var configuration = ConfigurationSection.Parse($"{header}\n!\nversion 15.2\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "!", "version 15.2" }));
    }

    [Test(Description = "A line can be indented less than the previous line and still belong to the same parent")]
    public void ParseIndention01()
    {
        var configuration = ConfigurationSection.Parse("""
            class-map match-any VOICE
              description voice
             match dscp ef
            !
            hostname x
            """);

        Assert.That(configuration.Descendants().Select(item => item.Path), Is.EqualTo(new[]
        {
            @"\class-map match-any VOICE",
            @"\class-map match-any VOICE\description voice",
            @"\class-map match-any VOICE\match dscp ef",
            @"\!",
            @"\hostname x"
        }));
    }

    [Test(Description = "Additional indentation only applies to the lines that have it")]
    public void ParseIndention02()
    {
        var text = """
            policy-map PM
             class A
              police cir 8000
                conform-action transmit
                exceed-action drop
             class B
              shape average 1000
            class-map match-any VOICE
              description voice
             match dscp ef
            interface Gi0/1

            """;

        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration.ToString(), Is.EqualTo(text));
        Assert.That(configuration["policy-map PM"]["class B"].AdditionalIndention, Is.EqualTo(0));
        Assert.That(configuration.Contains("policy-map PM", "class B", "shape average 1000"), Is.True);
    }

    [Test(Description = "A replacement can be used like any other section")]
    public void Replace03()
    {
        var configuration = ConfigurationSection.Parse("interface Gi0/1\n speed 100\ninterface Gi0/2\n speed 100\n");

        var replacement = configuration["interface Gi0/2"].Replace("interface Gi0/3", true);

        Assert.That(replacement.Parent, Is.SameAs(configuration));
        Assert.That(replacement.Path, Is.EqualTo(@"\interface Gi0/3"));
        Assert.That(configuration.ToString(), Is.EqualTo("interface Gi0/1\n speed 100\ninterface Gi0/3\n speed 100\n".Replace("\n", Environment.NewLine)));

        replacement.Replace("interface Gi0/4");
        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "interface Gi0/1", "interface Gi0/4" }));

        Assert.That(configuration.TryRemove("interface Gi0/4"), Is.True);
        Assert.That(configuration.Contains("interface Gi0/4"), Is.False);
    }

    [Test]
    public void GetOrAdd01()
    {
        var configuration = ConfigurationSection.Parse("interface Gi0/1\n speed 100\ninterface Gi0/2\n");

        Assert.That(configuration.GetOrAdd("interface Gi0/1"), Is.SameAs(configuration["interface Gi0/1"]));
        Assert.That(configuration["interface Gi0/1"].GetOrAdd("speed 100"), Is.SameAs(configuration["interface Gi0/1"]["speed 100"]));
        Assert.That(configuration.Descendants().Count(), Is.EqualTo(3));

        // a section with the same name as a sibling is still added as a child
        Assert.That(configuration["interface Gi0/1"].GetOrAdd("interface Gi0/2").Path, Is.EqualTo(@"\interface Gi0/1\interface Gi0/2"));
        Assert.That(configuration.GetOrAdd("vlan 10").Parent, Is.SameAs(configuration));
    }

    [Test(Description = "A section can be added to itself")]
    public void AddRange02()
    {
        var configuration = ConfigurationSection.Parse("a\nb\n b.1\nend\n");

        configuration["b"].AddRange(configuration["b"].Children());
        configuration.AddRange(new[] { configuration["a"], configuration["b"] });

        Assert.That(configuration.ToString(), Is.EqualTo("a\nb\n b.1\n b.1\na\nb\n b.1\n b.1\nend\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("  ")]
    [TestCase("    ")]
    public void AddIndention01(string indention)
    {
        var text = $"interface Ethernet1/1\n{indention}switchport\n{indention}no shutdown\nvlan 10\n";

        var edits = new Dictionary<string, Action<ConfigurationSection>>
        {
            ["Add"] = section => section.Add("new"),
            ["AddSection"] = section => section.Add(ConfigurationSection.Parse("new\n")),
            ["AddFirst"] = section => section.AddFirst("new"),
            ["AddRange"] = section => section.AddRange(ConfigurationSection.Parse("new\n").Children()),
            ["AddAfterSelf"] = section => section["switchport"].AddAfterSelf("new"),
            ["AddBeforeSelf"] = section => section["switchport"].AddBeforeSelf("new"),
            ["GetOrAdd"] = section => section.GetOrAdd("new"),
            ["Insert"] = section => section.Insert(1, "new"),
            ["Replace"] = section => section["switchport"].Replace("new"),
            ["ReplaceSection"] = section => section["switchport"].Replace(ConfigurationSection.Parse("new\n"))
        };

        foreach (var (name, edit) in edits)
        {
            var configuration = ConfigurationSection.Parse(text);
            edit(configuration["interface Ethernet1/1"]);

            var output = configuration.ToString();
            Assert.That(output, Does.Contain($"{Environment.NewLine}{indention}new{Environment.NewLine}"), name);

            var parsedOutput = ConfigurationSection.Parse(output);
            Assert.That(parsedOutput.Descendants().Select(item => item.Path), Is.EqualTo(configuration.Descendants().Select(item => item.Path)), name);
        }
    }

    [Test(Description = "The indentation of the source does not matter when moving sections to another configuration")]
    public void AddIndention02()
    {
        var configuration = ConfigurationSection.Parse("interface Gi0/1\n speed 100\n");
        var source = ConfigurationSection.Parse("interface Ethernet1/1\n  description test\n  service-policy\n    input PM\n");

        configuration["interface Gi0/1"].AddRange(source["interface Ethernet1/1"].Children());

        Assert.That(configuration.ToString(), Is.EqualTo("interface Gi0/1\n speed 100\n description test\n service-policy\n   input PM\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A configuration only has one end command, and it is always last")]
    public void AddEnd01()
    {
        var expected = "hostname x\nvlan 10\nvlan 20\nend\n".Replace("\n", Environment.NewLine);

        // both have an end command
        var configuration = ConfigurationSection.Parse("hostname x\nend\n");
        configuration.Add(ConfigurationSection.Parse("vlan 10\nend\n"));
        configuration.Add("vlan 20");
        configuration.Add("end");
        Assert.That(configuration.ToString(), Is.EqualTo(expected));

        // only the added section has an end command
        configuration = ConfigurationSection.Parse("hostname x\nvlan 20\n");
        configuration.Insert(1, ConfigurationSection.Parse("vlan 10\nend\n"));
        Assert.That(configuration.ToString(), Is.EqualTo(expected));

        // the children are added one at a time
        configuration = ConfigurationSection.Parse("hostname x\nend\n");
        configuration.AddRange(ConfigurationSection.Parse("vlan 10\nvlan 20\nend\n").Children());
        Assert.That(configuration.ToString(), Is.EqualTo(expected));
    }

    [Test(Description = "A removed section does not know about its former siblings")]
    public void Remove02()
    {
        var removals = new Dictionary<string, Action<ConfigurationSection, ConfigurationSection>>
        {
            ["RemoveSelf"] = (_, section) => section.RemoveSelf(),
            ["RemoveCommand"] = (configuration, section) => configuration.Remove(section.Command),
            ["RemoveSection"] = (configuration, section) => configuration.Remove(section),
            ["TryRemoveCommand"] = (configuration, section) => configuration.TryRemove(section.Command),
            ["TryRemoveSection"] = (configuration, section) => configuration.TryRemove(section),
            ["RemoveAt"] = (configuration, _) => configuration.RemoveAt(1),
            ["ICollection.Remove"] = (configuration, section) => ((ICollection<ConfigurationSection>)configuration).Remove(section),
            ["Clear"] = (configuration, _) => configuration.Clear(),
            ["Replace"] = (_, section) => section.Replace("x"),
            ["ReplaceSection"] = (_, section) => section.Replace(ConfigurationSection.Parse("x"))
        };

        foreach (var (name, remove) in removals)
        {
            var configuration = ConfigurationSection.Parse("a\nb\n b.1\n  b.1.1\nc\n");
            var removed = configuration["b"];
            remove(configuration, removed);

            var remaining = configuration.ToString();

            Assert.That(removed.Parent, Is.Null, name);
            Assert.That(removed.IsRoot, Is.False, name);
            Assert.That(removed.NextOrDefault(), Is.Null, name);
            Assert.That(removed.PreviousOrDefault(), Is.Null, name);
            Assert.Throws<IndexOutOfRangeException>(() => removed.Next(), name);
            Assert.Throws<IndexOutOfRangeException>(() => removed.Previous(), name);
            Assert.Throws<IndexOutOfRangeException>(() => removed.AddAfterSelf("z"), name);
            Assert.Throws<IndexOutOfRangeException>(() => removed.AddBeforeSelf("z"), name);
            Assert.That(configuration.ToString(), Is.EqualTo(remaining), name);

            // the removed section is still usable
            Assert.That(removed.ToString(), Is.EqualTo("b\n b.1\n  b.1.1\n".Replace("\n", Environment.NewLine)), name);
            Assert.That(removed["b.1"]["b.1.1"].Path, Is.EqualTo(@"\b\b.1\b.1.1"), name);
            Assert.That(removed["b.1"]["b.1.1"].Depth, Is.EqualTo(3), name);
            Assert.That(removed["b.1"]["b.1.1"].BaseCommand, Is.SameAs(removed), name);
        }
    }

    [Test(Description = "A clone has a parent, but is not one of its children until it is added")]
    public void Clone01()
    {
        var configuration = ConfigurationSection.Parse("a\nb\n");
        var clone = configuration["b"].CloneSelf(configuration);

        Assert.That(clone.NextOrDefault(), Is.Null);
        Assert.That(clone.PreviousOrDefault(), Is.Null);
        Assert.Throws<IndexOutOfRangeException>(() => clone.AddAfterSelf("z"));
        Assert.That(configuration.Count, Is.EqualTo(2));
    }

    [Test]
    public void Root01()
    {
        var configuration = ConfigurationSection.Parse("a\n");

        Assert.Throws<InvalidOperationException>(() => configuration.RemoveSelf());
        Assert.Throws<InvalidOperationException>(() => configuration.Replace("b"));
        Assert.Throws<InvalidOperationException>(() => configuration.Replace(ConfigurationSection.Parse("b")));
    }

    [Test(Description = "The inserted copy is returned, not the original")]
    public void Replace04()
    {
        var configuration = ConfigurationSection.Parse("a\nb\nc\n");
        var source = ConfigurationSection.Parse("x\n x.1\ny\n");

        var replacement = configuration["b"].Replace(source);
        replacement.Add("x.2");

        Assert.That(replacement, Is.SameAs(configuration["x"]));
        Assert.That(configuration.ToString(), Is.EqualTo("a\nx\n x.1\n x.2\ny\nc\n".Replace("\n", Environment.NewLine)));
        Assert.That(source["x"].Count, Is.EqualTo(1));

        Assert.Throws<ArgumentException>(() => configuration["a"].Replace(new ConfigurationSection()));
        Assert.That(configuration.Contains("a"), Is.True);
    }

    [Test(Description = "Sections are copied, so that a section never belongs to more than one configuration")]
    public void List01()
    {
        var source = ConfigurationSection.Parse("x\n x.1\n");

        var edits = new Dictionary<string, Action<ConfigurationSection>>
        {
            ["Indexer"] = configuration => configuration[1] = source["x"],
            ["Add"] = configuration => ((ICollection<ConfigurationSection>)configuration).Add(source["x"]),
            ["Insert"] = configuration => ((IList<ConfigurationSection>)configuration).Insert(1, source["x"])
        };

        foreach (var (name, edit) in edits)
        {
            var configuration = ConfigurationSection.Parse("a\nb\n");
            edit(configuration);

            Assert.That(configuration["x"], Is.Not.SameAs(source["x"]), name);
            Assert.That(configuration["x"].Parent, Is.SameAs(configuration), name);

            configuration["x"].RemoveSelf();
            Assert.That(configuration.Contains("x"), Is.False, name);
            Assert.That(source.ToString(), Is.EqualTo("x\n x.1\n".Replace("\n", Environment.NewLine)), name);
        }
    }

    [Test]
    public void Command02()
    {
        var configuration = ConfigurationSection.Parse("a\n a.1\n");

        Assert.That(configuration.DescendantsAndSelf().Select(item => item.Command), Is.EqualTo(new[] { "", "a", "a.1" }));
    }

    [Test(Description = "Nothing matches when there is nothing to search for")]
    public void Find03()
    {
        var configuration = ConfigurationSection.Parse("a\n");

        Assert.That(configuration.Find(), Is.Empty);
        Assert.That(configuration.Contains(), Is.False);
        Assert.That(configuration.Match(Array.Empty<string>()), Is.Empty);
        Assert.That(configuration.Search(Array.Empty<System.Text.RegularExpressions.Regex>()), Is.Empty);
    }

    [TestCase("")]
    [TestCase("  ")]
    public void AddBlank01(string line)
    {
        var configuration = ConfigurationSection.Parse("a\n");

        Assert.Throws<ArgumentException>(() => configuration.Add(line));
        Assert.Throws<ArgumentException>(() => configuration.Insert(0, line));
        Assert.Throws<ArgumentException>(() => configuration.GetOrAdd(line));
        Assert.Throws<ArgumentException>(() => configuration["a"].Replace(line));
        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public void AddIndention03()
    {
        var configuration = ConfigurationSection.Parse("a\n a.1\n");

        Assert.Throws<ArgumentOutOfRangeException>(() => configuration["a"].Add("a.2", -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => configuration["a"]["a.1"].Replace("a.2", -1));
        Assert.That(configuration.ToString(), Is.EqualTo("a\n a.1\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A copy of the root is a separate configuration")]
    public void Clone02()
    {
        var configuration = ConfigurationSection.Parse("a\n a.1\nb\n");
        var clone = configuration.CloneSelf(new ConfigurationSection());

        clone["a"].Add("a.2");

        Assert.That(clone.IsRoot, Is.True);
        Assert.That(clone.Parent, Is.Null);
        Assert.That(clone.ToString(), Is.EqualTo("a\n a.1\n a.2\nb\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration.ToString(), Is.EqualTo("a\n a.1\nb\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The result can be added to another JSON document")]
    public void Json05()
    {
        var document = new System.Text.Json.Nodes.JsonObject
        {
            ["configuration"] = ConfigurationSection.Parse("a\n a.1\nb\n").AsJson()
        };

        Assert.That(document.ToJsonString(), Is.EqualTo("""{"configuration":[{"a":["a.1"]},"b"]}"""));
    }

    [Test]
    public void Replace05()
    {
        var configuration = ConfigurationSection.Parse("interface Gi0/1\n speed 100\ninterface Gi0/2\n speed 100\n");

        Assert.That(configuration["interface Gi0/1"].Replace("interface Gi0/3").Count, Is.EqualTo(0));
        Assert.That(configuration["interface Gi0/2"].Replace("interface Gi0/4", keepChildren: true).Count, Is.EqualTo(1));
    }

    [Test(Description = "The quit command belongs to the certificate, and is indented with a tab")]
    public void ParseCertificate01()
    {
        var text = "crypto pki certificate chain TEST\n certificate self-signed 01\n  30820330 30820218\n  300D0609 2A864886\n  \tquit\n certificate ca 02\n  30820330 30820218\n  \tquit\nhostname x\n";
        var configuration = ConfigurationSection.Parse(text);

        var certificate = configuration["crypto pki certificate chain TEST"]["certificate self-signed 01"];
        Assert.That(certificate.Children().Select(item => item.Command), Is.EqualTo(new[] { "30820330 30820218", "300D0609 2A864886", "quit" }));

        var expected = text.Replace("\n", Environment.NewLine);
        Assert.That(configuration.ToString(), Is.EqualTo(expected));

        var copy = new ConfigurationSection();
        copy.Add(configuration);
        Assert.That(copy.ToString(), Is.EqualTo(expected));
    }

    [Test(Description = "The commands inside of a macro are not part of the configuration")]
    public void ParseMacro01()
    {
        var text = "hostname x\nmacro name TEST\ninterface Gi0/1\n shutdown\nend\n@\nvlan 10\nend\n".Replace("\n", Environment.NewLine);
        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "hostname x", "macro name TEST", "vlan 10", "end" }));
        Assert.That(configuration.ToString(), Is.EqualTo(text));

        // the macro is never closed
        configuration = ConfigurationSection.Parse("macro name TEST\nvlan 10\n");
        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "macro name TEST", "vlan 10" }));
    }

    [Test(Description = "Lines can be repeated, such as exit-address-family")]
    public void CompareRepeatedLines01()
    {
        var firstText = """
            router bgp 1
             address-family ipv4
              network 1.0.0.0
             exit-address-family
             !
             address-family ipv6
              network 2::/16
             exit-address-family
            """;

        var secondText = """
            router bgp 1
             address-family ipv4
              network 1.0.0.0
             exit-address-family
             !
             address-family ipv6
              network 2::/16
             exit-address-family
             !
             address-family vpnv4
              neighbor 1.1.1.1 activate
             exit-address-family
            """;

        var first = ConfigurationSection.Parse(firstText);
        var second = ConfigurationSection.Parse(secondText);

        // a configuration is the same as itself
        Assert.That(ConfigurationSection.Compare(first, first).Differences().Section, Is.Empty);
        Assert.That(ConfigurationSection.Compare(first, first).Patch().Section, Is.Empty);

        var expected = """
            router bgp 1
             address-family vpnv4
              neighbor 1.1.1.1 activate
             exit-address-family

            """;

        Assert.That(ConfigurationSection.Compare(first, second).UniqueToSecond().Section.ToString(), Is.EqualTo(expected));
        Assert.That(ConfigurationSection.Compare(first, second).Patch().Section.ToString(), Is.EqualTo(expected));

        // nothing is common when one side is empty
        var addedToEmpty = ConfigurationSection.Compare(new ConfigurationSection(), second);
        Assert.That(addedToEmpty.CommonToBoth().Section, Is.Empty);
        Assert.That(addedToEmpty.Merged.Section.Descendants().Select(item => item.Line), Is.EqualTo(second.Descendants().Select(item => item.Line).Where(item => item != "!")));
    }

    [Test(Description = "The order of access list entries matters")]
    public void CompareOrder01()
    {
        var first = ConfigurationSection.Parse("ip access-list extended TEST\n permit tcp any any\n deny ip any any\naccess-list 10 permit 10.0.0.1\naccess-list 10 deny any\n");
        var second = ConfigurationSection.Parse("ip access-list extended TEST\n deny ip any any\n permit tcp any any\naccess-list 10 deny any\naccess-list 10 permit 10.0.0.1\n");

        var comparisionResult = ConfigurationSection.Compare(first, second);

        // one of the two entries moved, the other one stayed
        Assert.That(comparisionResult.UniqueToFirst().Section.Descendants().Count(), Is.EqualTo(3));
        Assert.That(comparisionResult.UniqueToSecond().Section.Descendants().Count(), Is.EqualTo(3));

        // the merged entries are in the order of the second configuration when the entries that are only in the first are left out
        var merged = comparisionResult.Merged;
        var secondEntries = merged.Section.Descendants().Where(item => merged.SectionMatch[item].HasFlag(SectionMembership.Second)).Select(item => item.Line);
        Assert.That(secondEntries, Is.EqualTo(second.Descendants().Select(item => item.Line)));

        Assert.That(ConfigurationSection.Compare(first, first).Differences().Section, Is.Empty);
    }

    [Test(Description = "A new first entry is shown before the existing entries")]
    public void CompareOrder02()
    {
        var first = ConfigurationSection.Parse("ip access-list extended TEST\n permit ip any any\n");
        var second = ConfigurationSection.Parse("ip access-list extended TEST\n deny tcp any any\n permit ip any any\n");

        Assert.That(ConfigurationSection.Compare(first, second).Merged.ToString(), Is.EqualTo("  ip access-list extended TEST\n>  deny tcp any any\n   permit ip any any\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("hostname x\nvlan 10\nvlan 20\n", "vlan 20\nvlan 10\nhostname x\n")]
    [TestCase("interface Gi0/1\n speed 100\n duplex full\n", "interface Gi0/1\n duplex full\n speed 100\n")]
    [TestCase("ip access-list TEST\n  10 permit tcp any any\n  20 deny ip any any\n", "ip access-list TEST\n  20 deny ip any any\n  10 permit tcp any any\n")]
    public void CompareOrder03(string first, string second)
    {
        // the order of everything else does not matter, including entries that are ordered by a sequence number
        Assert.That(ConfigurationSection.Compare(ConfigurationSection.Parse(first), ConfigurationSection.Parse(second)).Differences().Section, Is.Empty);
    }

    [Test(Description = "Parents that did not change are not marked as changed")]
    public void ComparePatch03()
    {
        var first = ConfigurationSection.Parse("interface Gi0/1\n speed 10\n");
        var second = ConfigurationSection.Parse("interface Gi0/1\n speed 100\nvlan 10\n name test\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().ToString(), Is.EqualTo("  interface Gi0/1\n<  no speed 10\n  interface Gi0/1\n>  speed 100\n> vlan 10\n>  name test\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "Commands that only mark the end of a section cannot be removed")]
    public void ComparePatch04()
    {
        var first = ConfigurationSection.Parse("hostname x\nrouter bgp 1\n address-family ipv4\n exit-address-family\nend\n");
        var second = ConfigurationSection.Parse("hostname x\nrouter bgp 1\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().Section.ToString(), Is.EqualTo("router bgp 1\n no address-family ipv4\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase(" no ip address", " ip address 10.0.0.1 255.255.255.0", " ip address 10.0.0.1 255.255.255.0")]
    [TestCase(" no ip address\n mtu 9000", " mtu 9000", null)]
    [TestCase(" no shutdown", " shutdown", " shutdown")]
    [TestCase(" no cdp enable\n mtu 9000", " mtu 9000", " cdp enable")]
    public void ComparePatch05(string first, string second, string? expected)
    {
        var comparisionResult = ConfigurationSection.Compare(ConfigurationSection.Parse($"interface Gi0/1\n{first}\n"), ConfigurationSection.Parse($"interface Gi0/1\n{second}\n"));

        Assert.That(comparisionResult.Patch().Section.ToString(), Is.EqualTo(expected == null ? "" : $"interface Gi0/1\n{expected}\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "New entries end up in the right place")]
    public void ComparePatch06()
    {
        var first = ConfigurationSection.Parse("ip access-list extended WEB\n permit tcp any any eq 22\n permit tcp any any eq 80\n deny ip any any\n");
        var second = ConfigurationSection.Parse("ip access-list extended WEB\n permit tcp any any eq 22\n permit tcp any any eq 443\n permit tcp any any eq 80\n deny ip any any\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().Section.ToString(), Is.EqualTo("""
            ip access-list extended WEB
             no deny ip any any
             no permit tcp any any eq 80
            ip access-list extended WEB
             permit tcp any any eq 443
             permit tcp any any eq 80
             deny ip any any

            """));

        // nothing has to move when the new entry is last
        second = ConfigurationSection.Parse("ip access-list extended WEB\n permit tcp any any eq 22\n permit tcp any any eq 80\n deny ip any any\n remark last\n");
        Assert.That(ConfigurationSection.Compare(first, second).Patch().Section.ToString(), Is.EqualTo("ip access-list extended WEB\n remark last\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "Removing one entry of a numbered access list removes all of them")]
    public void ComparePatch07()
    {
        var first = ConfigurationSection.Parse("access-list 10 permit 10.0.0.1\naccess-list 10 permit 10.0.0.2\naccess-list 10 permit 10.0.0.3\naccess-list 20 permit any\nhostname x\n");
        var second = ConfigurationSection.Parse("access-list 10 permit 10.0.0.1\naccess-list 10 permit 10.0.0.3\naccess-list 20 permit any\nhostname x\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().Section.ToString(), Is.EqualTo("""
            no access-list 10
            access-list 10 permit 10.0.0.1
            access-list 10 permit 10.0.0.3

            """));
    }

    [Test(Description = "A policy map class is moved together with its children")]
    public void ComparePatch08()
    {
        var first = ConfigurationSection.Parse("policy-map PM\n class A\n  priority 100\n class B\n  bandwidth 100\n");
        var second = ConfigurationSection.Parse("policy-map PM\n class C\n  bandwidth 50\n class A\n  priority 100\n class B\n  bandwidth 200\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().Section.ToString(), Is.EqualTo("""
            policy-map PM
             class B
              no bandwidth 100
             no class B
             no class A
            policy-map PM
             class C
              bandwidth 50
             class A
              priority 100
             class B
              bandwidth 200

            """));
    }

    [Test(Description = "An indented configuration ends at its end command")]
    public void ParseEnd01()
    {
        var configuration = ConfigurationSection.Parse("  hostname x\n  interface Gi0/1\n   shutdown\n  end\nswitch#\n");

        Assert.That(configuration.ToString(), Is.EqualTo("hostname x\ninterface Gi0/1\n shutdown\nend\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The end command is last, even when the position of a command is explicit")]
    public void AddEnd02()
    {
        var configuration = ConfigurationSection.Parse("hostname x\n");

        configuration.Insert(0, "end");
        configuration.Insert(2, "vlan 10");
        configuration["end"].AddAfterSelf("vlan 20");
        configuration["end"].AddAfterSelf(ConfigurationSection.Parse("vlan 30\nend\n"));
        Assert.That(configuration.AddFirst("end"), Is.SameAs(configuration["end"]));

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "hostname x", "vlan 10", "vlan 20", "vlan 30", "end" }));
    }

    [Test(Description = "Banners are found when the whole configuration is indented, but not when they belong to another command")]
    public void Banner12()
    {
        var configuration = ConfigurationSection.Parse("  hostname x\n  banner motd ^\n  end\n  ^\n  group-policy TEST\n   banner motd ^\n   end\n   ^\n  end\n");

        Assert.That(configuration.Children().Select(item => item.Command), Is.EqualTo(new[] { "hostname x", "banner motd ^", "group-policy TEST", "end" }));
        Assert.That(configuration["group-policy TEST"].Children().Select(item => item.Command), Is.EqualTo(new[] { "banner motd ^", "end", "^" }));
    }

    [Test(Description = "Two access lists can be compared directly")]
    public void CompareOrder04()
    {
        var first = ConfigurationSection.Parse("ip access-list extended A\n permit ip any any\n");
        var second = ConfigurationSection.Parse("ip access-list extended B\n deny tcp any any\n permit ip any any\n");

        var merged = ConfigurationSection.Compare(first["ip access-list extended A"], second["ip access-list extended B"]).Merged;

        Assert.That(merged.ToString(), Is.EqualTo("> deny tcp any any\n  permit ip any any\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("a\nb\n", "a\nend\n", "  a\n< b\n> end\n")]
    [TestCase("a\nend\n", "b\na\nc\n", "  a\n> c\n> b\n< end\n")]
    public void CompareEnd01(string first, string second, string expected)
    {
        var comparisionResult = ConfigurationSection.Compare(ConfigurationSection.Parse(first), ConfigurationSection.Parse(second));

        Assert.That(comparisionResult.Merged.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "Sections are found no matter what order they are looked up in")]
    public void IndexOf01()
    {
        var configuration = ConfigurationSection.Parse(string.Concat(Enumerable.Range(0, 50).Select(item => $"vlan {item}\n")));
        var random = new Random(1);

        for (var iteration = 0; iteration < 500; iteration++)
        {
            var index = random.Next(configuration.Count);

            Assert.That(configuration.IndexOf(configuration[index]), Is.EqualTo(index));

            if (iteration % 7 == 0)
                configuration[index].AddBeforeSelf($"new {iteration}");
            else if (iteration % 11 == 0)
                configuration[index].RemoveSelf();
        }

        Assert.That(configuration.IndexOf(new ConfigurationSection()), Is.EqualTo(-1));
    }

    [Test(Description = "The indention belongs to the parent, so changing it moves all of the children")]
    public void ChildIndention01()
    {
        var configuration = ConfigurationSection.Parse("""
            interface Ethernet1/1
              switchport
              no shutdown
            vlan 10
             name Test
            """);

        var section = configuration["interface Ethernet1/1"];
        Assert.That(section.AdditionalChildIndention, Is.EqualTo(1));
        Assert.That(section["switchport"].AdditionalIndention, Is.EqualTo(1));

        section.AdditionalChildIndention = 3;
        section.Add("mtu 9216");
        configuration["vlan 10"].Add("state active", 1);

        // top level commands are never indented
        configuration.AdditionalChildIndention = 5;
        Assert.That(configuration.AdditionalChildIndention, Is.EqualTo(0));

        Assert.That(configuration.ToString(), Is.EqualTo("""
            interface Ethernet1/1
                switchport
                no shutdown
                mtu 9216
            vlan 10
              name Test
              state active

            """));

        Assert.That(() => section.AdditionalChildIndention = -1, Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test(Description = "An uneven configuration keeps its whitespace until a section is added")]
    public void ChildIndention02()
    {
        var text = string.Join(Environment.NewLine, "interface Ethernet1/1", "   switchport", " mtu 9216", "vlan 10", "");
        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration.ToString(), Is.EqualTo(text));
        Assert.That(configuration.CloneSelf(configuration).ToString(), Is.EqualTo(text));

        configuration["interface Ethernet1/1"].Add("no shutdown");

        Assert.That(configuration.ToString(), Is.EqualTo(string.Join(Environment.NewLine, "interface Ethernet1/1", "   switchport", "   mtu 9216", "   no shutdown", "vlan 10", "")));
    }

    [TestCase("hostname router1\nvlan 10\n name Test\n", "Configuration of router1, top level commands: 2")]
    [TestCase("vlan 10\n name Test\n", "Configuration, top level commands: 1")]
    [TestCase("", "Configuration, top level commands: 0")]
    public void DebuggerText01(string text, string expected)
    {
        var debuggerText = typeof(ConfigurationSection).GetProperty("DebuggerText", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.That(debuggerText.GetValue(ConfigurationSection.Parse(text)), Is.EqualTo(expected));
    }

    [Test(Description = "Comments are kept unless they are removed by an option")]
    public void RemoveComments01()
    {
        var text = """
            ! Last configuration change at 01:15:54 UTC Thu Jun 13 2024 by admin
            interface Ethernet1/1
             ! uplink
             switchport
            # another comment
            banner motd ^
            ! not a comment
            # not a comment
            ^
            !
            end

            """;

        Assert.That(ConfigurationSection.Parse(text).ToString(), Is.EqualTo(text));
        Assert.That(ConfigurationSection.Parse(text).Descendants().Count(item => item.IsComment), Is.EqualTo(4));

        var configuration = ConfigurationSection.Parse(text, new ConfigurationOptions { RemoveComments = true });

        Assert.That(configuration.ToString(), Is.EqualTo("""
            interface Ethernet1/1
             switchport
            banner motd ^
            ! not a comment
            # not a comment
            ^
            end

            """));
    }

    [Test(Description = "Comments are not differences, no matter how they start")]
    public void CompareComments01()
    {
        var first = ConfigurationSection.Parse("! one\n# two\nvlan 10\n");
        var second = ConfigurationSection.Parse("# three\nvlan 10\n");

        Assert.That(ConfigurationSection.Compare(first, second).Differences().Section, Is.Empty);
    }

    [Test(Description = "Removing a section returns its parent, so that calls can be chained")]
    public void Remove03()
    {
        var configuration = ConfigurationSection.Parse("interface Ethernet1/1\n speed 100\n duplex full\n mtu 9216\n shutdown\n");
        var section = configuration["interface Ethernet1/1"];

        Assert.That(section["speed 100"].RemoveSelf(), Is.SameAs(section));
        Assert.That(section.Remove("duplex full").Remove(section["mtu 9216"]), Is.SameAs(section));
        Assert.That(section.Children().Select(item => item.Command), Is.EqualTo(new[] { "shutdown" }));
    }

    [TestCase("a\nb\n", "b\nend\n")]
    [TestCase("a\nb\nend\n", "b\nend\n")]
    public void ReplaceEnd01(string text, string expected)
    {
        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration["a"].Replace("end"), Is.SameAs(configuration.Last()));
        Assert.That(configuration.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The end command can be replaced and added again")]
    public void ReplaceEnd02()
    {
        var configuration = ConfigurationSection.Parse("a\nend\n");

        configuration["end"].Replace("b");
        configuration.Add("end");
        configuration.Add("c");

        Assert.That(configuration.Select(item => item.Command), Is.EqualTo(new[] { "a", "b", "c", "end" }));
    }

    [Test(Description = "Adding a section returns the copy that was added")]
    public void AddSection01()
    {
        var configuration = ConfigurationSection.Parse("a\nb\nend\n");
        var source = ConfigurationSection.Parse("x\n x.1\nend\n");

        var newSections = new[]
        {
            configuration.Add(source["x"]),
            configuration.AddFirst(source["x"]),
            configuration.Insert(1, source["x"]),
            configuration["b"].AddAfterSelf(source["x"]),
            configuration["b"].AddBeforeSelf(source["x"])
        };

        Assert.That(newSections.Distinct().Count(), Is.EqualTo(newSections.Length));
        Assert.That(newSections, Is.All.Matches<ConfigurationSection>(item => item.Parent == configuration && configuration.IndexOf(item) >= 0 && item != source["x"]));
        Assert.That(configuration.Add(source["end"]), Is.SameAs(configuration.Last()));

        // there is more than one new section when a whole configuration is added
        Assert.That(configuration["a"].Add(source), Is.SameAs(configuration["a"]));
        Assert.That(configuration.Contains("a", "x", "x.1"), Is.True);
    }

    [Test]
    public void TryAdd01()
    {
        var configuration = ConfigurationSection.Parse("a\n a.1\nend\n");

        Assert.That(configuration.TryAdd("a"), Is.False);
        Assert.That(configuration.TryAdd("a", out var existingSection), Is.False);
        Assert.That(existingSection, Is.SameAs(configuration["a"]));

        Assert.That(configuration.TryAdd("b", out var newSection), Is.True);
        Assert.That(newSection, Is.SameAs(configuration["b"]));

        Assert.That(configuration.TryAdd("end"), Is.False);
        Assert.That(configuration.ToString(), Is.EqualTo("a\n a.1\nb\nend\n".Replace("\n", Environment.NewLine)));
    }

    [Test]
    public void TryAdd02()
    {
        var configuration = ConfigurationSection.Parse("a\n a.1\n");
        var source = ConfigurationSection.Parse("a\n a.2\nb\n b.1\n");

        Assert.That(configuration.TryAdd(source["a"], out var existingSection), Is.False);
        Assert.That(existingSection, Is.SameAs(configuration["a"]));
        Assert.That(configuration.TryAdd(source["b"]), Is.True);
        Assert.That(configuration.ToString(), Is.EqualTo("a\n a.1\nb\n b.1\n".Replace("\n", Environment.NewLine)));
        Assert.Throws<ArgumentException>(() => configuration.TryAdd(source));
    }

    [Test(Description = "A section can be copied to another configuration together with its ancestors")]
    public void AddWithAncestors01()
    {
        var source = ConfigurationSection.Parse("""
            router bgp 65000
              bgp log-neighbor-changes
              address-family ipv4
                network 10.0.0.0
                network 10.1.0.0
              address-family ipv6
                network 2001:db8::/32
            """);

        var configuration = ConfigurationSection.Parse("hostname test\nend\n");

        var newSection = configuration.AddWithAncestors(source["router bgp 65000"]["address-family ipv4"]["network 10.1.0.0"]);
        configuration.AddWithAncestors(source["router bgp 65000"]["address-family ipv6"]);
        configuration.AddWithAncestors(source["router bgp 65000"]["address-family ipv4"]["network 10.0.0.0"]);

        Assert.That(newSection.Path, Is.EqualTo(@"\router bgp 65000\address-family ipv4\network 10.1.0.0"));
        Assert.That(configuration.ToString(), Is.EqualTo("""
            hostname test
            router bgp 65000
              address-family ipv4
                network 10.1.0.0
                network 10.0.0.0
              address-family ipv6
                network 2001:db8::/32
            end

            """));

        Assert.Throws<InvalidOperationException>(() => newSection.AddWithAncestors(source["router bgp 65000"]));
    }

    private static readonly ConfigurationOptions SpecializedOptions = new() { SectionFactories = [InterfaceSection.TryCreate, PasswordSection.TryCreate, RangeSection.AllowedVlans, RangeSection.CreateFactory("vlan")] };

    [Test(Description = "A list of numbers can be spread over more than one command")]
    public void RangeSection01()
    {
        var configuration = ConfigurationSection.Parse("""
            vlan 10,20-22
            vlan 30
            vlan access-map test 10
            interface Ethernet1/1
             switchport trunk allowed vlan 5,10-12
             switchport trunk allowed vlan add 20,30
             switchport mode trunk
            interface Ethernet1/2
             switchport trunk allowed vlan none

            """, SpecializedOptions);

        var section = (RangeSection)configuration["interface Ethernet1/1"][1];
        Assert.That(section.Numbers, Is.EqualTo(new[] { 5, 10, 11, 12, 20, 30 }));
        Assert.That(configuration.OfType<RangeSection>().Select(item => item.Numbers), Is.EqualTo(new[] { new[] { 10, 20, 21, 22 }, new[] { 30 } }));
        Assert.That(configuration["interface Ethernet1/2"][0], Is.Not.InstanceOf<RangeSection>());

        section.Update(new[] { 7, 3, 1, 2, 7 });
        Assert.That(configuration["interface Ethernet1/1"].Select(item => item.Command), Is.EqualTo(new[] { "switchport trunk allowed vlan 1-3,7", "switchport mode trunk" }));

        // every other number, so that the list is as long as it can be
        var numbers = Enumerable.Range(1, 100).Select(item => item * 2).ToList();
        section.Update(numbers);

        Assert.That(section.Numbers, Is.EqualTo(numbers));
        Assert.That(configuration["interface Ethernet1/1"].Count, Is.GreaterThan(3));
        Assert.That(configuration["interface Ethernet1/1"].Skip(1).SkipLast(1), Is.All.Matches<ConfigurationSection>(item => item.Command.StartsWith("switchport trunk allowed vlan add ") && item.Command.Length <= 80));

        var parsedSection = (RangeSection)ConfigurationSection.Parse(configuration.ToString(), SpecializedOptions)["interface Ethernet1/1"][0];
        Assert.That(parsedSection.Numbers, Is.EqualTo(numbers));

        Assert.Throws<ArgumentException>(() => section.Update(Array.Empty<int>()));
        Assert.Throws<ArgumentOutOfRangeException>(() => section.Update(new[] { -1 }));
    }

    [TestCase("vlan 5-1")]
    [TestCase("vlan 1-999999999")]
    [TestCase("vlan 99999999999")]
    [TestCase("vlan 1,,2")]
    [TestCase("vlan")]
    public void RangeSection02(string command)
    {
        var configuration = ConfigurationSection.Parse(command, SpecializedOptions);

        Assert.That(configuration[command], Is.Not.InstanceOf<RangeSection>());
    }

    [TestCase("enable secret 9 $9$abc", 9, "$9$abc", "enable secret 0 new")]
    [TestCase("enable secret level 5 5 $1$abc", 5, "$1$abc", "enable secret level 5 0 new")]
    [TestCase("enable password test", null, "test", "enable password 0 new")]
    [TestCase("username admin privilege 15 secret 5 $1$abc", 5, "$1$abc", "username admin privilege 15 secret 0 new")]
    [TestCase("tacacs-server host 10.0.0.1 key 7 0822455D0A16", 7, "0822455D0A16", "tacacs-server host 10.0.0.1 key 0 new")]
    [TestCase("username admin password 5 $5$abc  role network-admin", 5, "$5$abc", "username admin password 0 new  role network-admin")]
    public void PasswordSection01(string command, int? encryptionType, string password, string updatedCommand)
    {
        var configuration = ConfigurationSection.Parse(command, SpecializedOptions);
        var section = (PasswordSection)configuration[0];

        Assert.That(section.EncryptionType, Is.EqualTo(encryptionType));
        Assert.That(section.Password, Is.EqualTo(password));
        Assert.Throws<ArgumentException>(() => section.Update("a\nno enable secret"));

        section.Update("new", 0);
        Assert.That(configuration.ToString(), Is.EqualTo(updatedCommand + Environment.NewLine));
    }

    [Test(Description = "The number of a key in a key chain is not a password")]
    public void PasswordSection02()
    {
        var configuration = ConfigurationSection.Parse("key chain test\n key 1\n  key-string 7 0822455D0A16\ntacacs server test\n key test\n", SpecializedOptions);

        Assert.That(configuration.Descendants().OfType<PasswordSection>().Select(item => item.Command), Is.EqualTo(new[] { "key-string 7 0822455D0A16", "key test" }));
    }

    [Test]
    public void InterfaceSection01()
    {
        var configuration = ConfigurationSection.Parse("interface Ethernet1/1\n  switchport\n  shutdown\n", SpecializedOptions);
        var section = (InterfaceSection)configuration[0];

        Assert.That(section.Name, Is.EqualTo("Ethernet1/1"));
        Assert.That(section.Description, Is.Null);
        Assert.That(section.IsShutdown, Is.True);

        section.Description = "test";
        section.IsShutdown = false;
        Assert.That(configuration.ToString(), Is.EqualTo("interface Ethernet1/1\n  description test\n  switchport\n  no shutdown\n".Replace("\n", Environment.NewLine)));

        section.Description = "test 2";
        section.IsShutdown = null;
        Assert.That(section.Select(item => item.Command), Is.EqualTo(new[] { "description test 2", "switchport" }));

        section.Description = null;
        Assert.That(section.Select(item => item.Command), Is.EqualTo(new[] { "switchport" }));
        Assert.Throws<ArgumentException>(() => section.Description = "a\nb");
    }

    [Test(Description = "Specialized sections are also created when a command is added, and keep their type when they are copied")]
    public void SectionFactory01()
    {
        var configuration = ConfigurationSection.Parse("vlan 10\n", SpecializedOptions);

        Assert.That(configuration.Add("interface Ethernet1/1").Add("switchport trunk allowed vlan 10"), Is.InstanceOf<RangeSection>());
        Assert.That(configuration["vlan 10"].Replace("vlan 11"), Is.InstanceOf<RangeSection>());

        var copy = new ConfigurationSection();
        copy.Add(configuration);
        ((RangeSection)copy["vlan 11"]).Update(new[] { 12 });

        Assert.That(copy.Descendants().Select(item => item.GetType()), Is.EqualTo(new[] { typeof(RangeSection), typeof(InterfaceSection), typeof(RangeSection) }));
        Assert.That(configuration.Contains("vlan 11"), Is.True);
        Assert.That(configuration.CloneSelf(configuration).Add("vlan 13"), Is.InstanceOf<RangeSection>());
    }

    [Test(Description = "A factory has to return a new section with the same command")]
    public void SectionFactory02()
    {
        var other = ConfigurationSection.Parse("a\nb\n");
        var options = new ConfigurationOptions { SectionFactories = [(_, _) => other["a"]] };

        Assert.Throws<InvalidOperationException>(() => ConfigurationSection.Parse("a\n", options));
    }

    [TestCase("password encryption aes")]
    [TestCase("key config-key password-encrypt")]
    [TestCase("username admin password 7 abc common-criteria-policy test")]
    [TestCase("username admin privilege 15")]
    [TestCase("enable password level 5")]
    public void PasswordSection03(string command)
    {
        Assert.That(ConfigurationSection.Parse(command, SpecializedOptions)[0], Is.Not.InstanceOf<PasswordSection>());
    }

    private static CommandSyntaxExplorer CreateSyntaxExplorer(List<string> requests, int maximumDepth = 5, int maximumRequests = 1000)
    {
        var help = new Dictionary<string, string>
        {
            [""] = "Configure commands:\r\n  shutdown    Shutdown the selected interface\r\n  switchport  Set switching mode\r\n              characteristics\r\n\r\n",
            ["shutdown "] = "  <cr>\r\n",
            ["switchport "] = "  access  Set access mode\r\n  trunk   Set trunking characteristics\r\n  <cr>\r\n",
            ["switchport access "] = "  vlan  Set VLAN when interface is in access mode\r\n",
            ["switchport access vlan "] = "  <1-4094>  VLAN ID of the VLAN when this port is in access mode\r\n  dynamic   When in access mode, this interfaces VLAN is controlled by VMPS\r\n",
            ["switchport access vlan 1 "] = "  <cr>\r\n",
            ["switchport access vlan dynamic "] = "  <cr>\r\n",
            ["switchport trunk "] = "  description  A label\r\n",
            ["switchport trunk description "] = "  LINE  The rest of the command\r\n"
        };

        return new CommandSyntaxExplorer((command, _) =>
        {
            requests.Add(command);
            return Task.FromResult(help.GetValueOrDefault(command, "% Unrecognized command\r\n"));
        }) { MaximumDepth = maximumDepth, MaximumRequests = maximumRequests };
    }

    [Test]
    public async Task CommandSyntax01()
    {
        var requests = new List<string>();
        var syntax = await CreateSyntaxExplorer(requests).ExploreAsync("");

        Assert.That(syntax.GetCommands(), Is.EqualTo(new[]
        {
            "shutdown",
            "switchport",
            "switchport access vlan <1-4094>",
            "switchport access vlan dynamic",
            "switchport trunk description LINE ..."
        }));

        Assert.That(syntax.Children[1].Description, Is.EqualTo("Set switching mode characteristics"));
        Assert.That(requests, Is.Unique);
        Assert.That(requests, Has.None.Contains("\n"));

        var accessSyntax = await CreateSyntaxExplorer(new List<string>()).ExploreAsync("switchport access");
        Assert.That(accessSyntax.GetCommands(), Is.EqualTo(new[] { "switchport access vlan <1-4094>", "switchport access vlan dynamic" }));
    }

    [Test(Description = "The syntax that was not explored is marked")]
    public async Task CommandSyntax02()
    {
        var requests = new List<string>();
        var depthSyntax = await CreateSyntaxExplorer(requests, maximumDepth: 2).ExploreAsync("");
        Assert.That(depthSyntax.GetCommands(), Is.EqualTo(new[] { "shutdown", "switchport", "switchport access ...", "switchport trunk ..." }));

        requests.Clear();
        await CreateSyntaxExplorer(requests, maximumRequests: 3).ExploreAsync("");
        Assert.That(requests, Has.Count.EqualTo(3));
    }

    [TestCase("A.B.C.D", "IP address", "192.0.2.1")]
    [TestCase("A.B.C.D", "IP subnet mask", "255.255.255.0")]
    [TestCase("A.B.C.D", "OSPF wild card bits", "0.0.0.255")]
    [TestCase("A.B.C.D", "Wildcard bits", "0.0.0.255")]
    [TestCase("Hostname or A.B.C.D", "IP address of the server", "192.0.2.1")]
    [TestCase("X:X:X:X::X/<0-128>", "IPv6 prefix", "2001:db8::/64")]
    [TestCase("<0-65535>", "Number", "0")]
    [TestCase("GigabitEthernet", "GigabitEthernet IEEE 802.3z", "GigabitEthernet")]
    [TestCase("LINE", "Description", null)]
    public void CommandSyntaxSample01(string token, string description, string? expected)
    {
        Assert.That(CommandSyntaxExplorer.GetDefaultSample("", new CommandSyntax(token, description)), Is.EqualTo(expected));
    }

    private const string CorrectConfiguration = """
        version 16.9
        router bgp 1
         neighbor 10.0.0.1 activate
         address-family ipv4
          neighbor 10.0.0.1 activate
         exit-address-family
         address-family vpnv4
          neighbor 10.0.0.1 activate
          neighbor 10.0.0.2 activate
         exit-address-family
        vlan 10
        end

        """;

    private static ConfigurationSection ParseWithFixups(string configuration, params ConfigurationFixup[] fixups)
    {
        return ConfigurationSection.Parse(configuration, new ConfigurationOptions { Fixups = fixups });
    }

    /// <summary>
    ///     The same command is valid at two levels, and is only wrong in one address family of one version
    /// </summary>
    private class MisplacedActivateFixup : ConfigurationFixup
    {
        public override void OnLine(LineContext line)
        {
            if (line.Command.StartsWith("neighbor ") && line.Command.EndsWith(" activate") && line.Root.Contains("version 16.9") && line.FindOpen("address-family vpnv4") is { } addressFamily)
                line.MoveUnder(addressFamily);
        }
    }

    /// <summary>
    ///     Calls a function for each line, and for the configuration
    /// </summary>
    private class TestFixup(Action<LineContext>? onLine = null, Action<ConfigurationSection>? onParsed = null) : ConfigurationFixup
    {
        public override void OnLine(LineContext line)
        {
            onLine?.Invoke(line);
        }

        public override void OnParsed(ConfigurationSection configuration)
        {
            onParsed?.Invoke(configuration);
        }
    }

    [Test(Description = "A line at the wrong indent level is moved, recorded, and written at the correct level")]
    public void FixupMove01()
    {
        var mangledConfiguration = CorrectConfiguration.Replace("vpnv4\n  neighbor 10.0.0.1 activate\n  neighbor".Replace("\n", Environment.NewLine), "vpnv4\n neighbor 10.0.0.1 activate\n neighbor".Replace("\n", Environment.NewLine));
        Assert.That(mangledConfiguration, Is.Not.EqualTo(CorrectConfiguration));

        var configuration = ParseWithFixups(mangledConfiguration, new MisplacedActivateFixup());

        Assert.That(configuration.ToString(), Is.EqualTo(CorrectConfiguration));
        Assert.That(configuration.AppliedFixups.Select(item => item.ToString()), Is.EqualTo(new[]
        {
            @"MisplacedActivateFixup: line 8 'neighbor 10.0.0.1 activate' moved under \router bgp 1\address-family vpnv4",
            @"MisplacedActivateFixup: line 9 'neighbor 10.0.0.2 activate' moved under \router bgp 1\address-family vpnv4"
        }));

        // another version does not have the problem
        var otherVersion = mangledConfiguration.Replace("version 16.9", "version 17.3");
        Assert.That(ParseWithFixups(otherVersion, new MisplacedActivateFixup()).ToString(), Is.EqualTo(otherVersion));
    }

    [Test(Description = "A correct configuration is not changed")]
    public void FixupMove02()
    {
        var configuration = ParseWithFixups(CorrectConfiguration, new MisplacedActivateFixup());

        Assert.That(configuration.ToString(), Is.EqualTo(CorrectConfiguration));
        Assert.That(configuration.AppliedFixups, Is.Empty);
        Assert.That(ConfigurationSection.Parse(CorrectConfiguration).AppliedFixups, Is.Empty);
    }

    [Test(Description = "The lines that are not parsed yet decide if a command is at the wrong level")]
    public void FixupMove03()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "switchport" && line.NextLine?.IndentionLevel > 0 && line.PreviousSection?.BaseCommand is { } section && section.Command.StartsWith("interface "))
                line.MoveUnder(section);
        });

        // the stray line with one space does not change the indention that the rest of the configuration uses
        var otherLines = string.Concat(Enumerable.Range(2, 10).Select(number => $"interface Ethernet1/{number}\n  mtu 9216\n")) + "vlan 10\n name test\n";
        var configuration = ParseWithFixups($"interface Ethernet1/1\nswitchport\n  no shutdown\n  mtu 9216\n{otherLines}", fixup);
        Assert.That(configuration.ToString(), Is.EqualTo($"interface Ethernet1/1\n  switchport\n  no shutdown\n  mtu 9216\n{otherLines}".Replace("\n", Environment.NewLine)));

        Assert.That(ParseWithFixups("interface Ethernet1/1\nswitchport\nvlan 10\n", fixup).AppliedFixups, Is.Empty);
    }

    [Test(Description = "The children of a line only move with it when they are also at the wrong level")]
    public void FixupMove04()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command.StartsWith("class ") && line.PreviousSection?.BaseCommand is { } section && section.Command.StartsWith("policy-map "))
                line.MoveUnder(section, line.NextLine?.IndentionLevel == 1);
        });

        var expected = "policy-map A\n class X\n  police 1\n class Y\n  police 2\n   conform-action transmit\n  shape 3\nclass-map Z\n match any\n".Replace("\n", Environment.NewLine);

        Assert.That(ParseWithFixups("policy-map A\n class X\n  police 1\nclass Y\n police 2\n  conform-action transmit\n shape 3\nclass-map Z\n match any\n", fixup).ToString(), Is.EqualTo(expected));
        Assert.That(ParseWithFixups("policy-map A\n class X\n  police 1\nclass Y\n  police 2\n   conform-action transmit\n  shape 3\nclass-map Z\n match any\n", fixup).ToString(), Is.EqualTo(expected));
    }

    [Test(Description = "A block can move inside of another block that moves")]
    public void FixupMove05()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "b" && line.FindOpen("a") is { } outerSection)
                line.MoveUnder(outerSection, true);
            else if (line.Command == "d" && line.FindOpen("c") is { } innerSection)
                line.MoveUnder(innerSection, true);
        });

        // b and everything below it is one level too shallow, and d is one more
        var configuration = ParseWithFixups("a\nb\n c\n d\n  e\n f\ng\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("a\n b\n  c\n   d\n    e\n  f\ng\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A line that is indented too much can move to the top level")]
    public void FixupMove06()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command.StartsWith("vlan "))
                line.MoveUnder(line.Root, true);
        });

        var configuration = ParseWithFixups("interface Ethernet1/1\n shutdown\n vlan 10\n  name test\nend\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("interface Ethernet1/1\n shutdown\nvlan 10\n name test\nend\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration.AppliedFixups.Single().Description, Is.EqualTo("moved to the top level"));
    }

    [Test(Description = "A line cannot move to a section that is already complete")]
    public void FixupMove07()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "c")
                line.MoveUnder(line.Root["a"]);
        });

        Assert.Throws<InvalidOperationException>(() => ParseWithFixups("a\nb\nc\n", fixup));
    }

    [Test]
    public void FixupLine01()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "bogus")
                line.Remove();
            else if (line.Command.StartsWith("intrface "))
                line.Replace(line.Command.Replace("intrface", "interface"));
        });

        // the text of a banner is not a command
        var configuration = ParseWithFixups("bogus\nbanner motd ^\nbogus\n^\nintrface Ethernet1/1\n bogus\n shutdown\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("banner motd ^\nbogus\n^\ninterface Ethernet1/1\n shutdown\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration.AppliedFixups.Select(item => (item.Line!.Number, item.Description)), Is.EqualTo(new[] { (1, "removed"), (5, "changed to 'interface Ethernet1/1'"), (6, "removed") }));
    }

    [Test(Description = "A command that the device left out can become the parent of the lines after it")]
    public void FixupInsert01()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command.StartsWith("network ") && line.Parent.Command.StartsWith("router bgp "))
                line.MoveUnder(line.FindOpen("address-family ipv4") ?? line.InsertBefore("address-family ipv4"));
        });

        var configuration = ParseWithFixups("router bgp 1\n network 10.0.0.0\n network 10.1.0.0\n exit-address-family\nend\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("router bgp 1\n address-family ipv4\n  network 10.0.0.0\n  network 10.1.0.0\n exit-address-family\nend\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration.AppliedFixups.Select(item => item.Description), Is.EqualTo(new[] { "inserted 'address-family ipv4' before it", @"moved under \router bgp 1\address-family ipv4", @"moved under \router bgp 1\address-family ipv4" }));
    }

    [Test]
    public void FixupInsert02()
    {
        var topLevelFixup = new TestFixup(line =>
        {
            if (line.Command == "vlan 20")
                line.InsertBefore("vlan 15");
        });

        var configuration = ParseWithFixups("vlan 10\n   name a\nvlan 20\n   name b\n", topLevelFixup);
        Assert.That(configuration.ToString(), Is.EqualTo("vlan 10\n   name a\nvlan 15\nvlan 20\n   name b\n".Replace("\n", Environment.NewLine)));

        Assert.Throws<ArgumentException>(() => ParseWithFixups("vlan 10\n", new TestFixup(line => line.InsertBefore("end"))));
        Assert.Throws<ArgumentException>(() => ParseWithFixups("vlan 10\n", new TestFixup(line => line.InsertBefore("a\nb"))));
        Assert.Throws<ArgumentException>(() => ParseWithFixups("vlan 10\n", new TestFixup(line => line.Replace(" "))));
    }

    [Test(Description = "A fixup knows what was parsed, and where it is in the text")]
    public void FixupContext01()
    {
        var contexts = new List<string>();
        var fixup = new TestFixup(line => contexts.Add($"{line.Source.Number} {line.Command} | parent {line.Parent.Path} | previous {line.PreviousSection?.Command} | open {string.Join(",", line.OpenSections.Select(section => section.Command))} | parsed {line.Root.Descendants().Count()} | next {line.NextLine?.Command} | left {line.UnparsedLines.Count()}"));

        ParseWithFixups("Building configuration...\n\na\n b\n  c\n\n d\n! note\ne\n", fixup);

        Assert.That(contexts, Is.EqualTo(new[]
        {
            @"3 a | parent \ | previous  | open  | parsed 0 | next b | left 5",
            @"4 b | parent \a | previous a | open a | parsed 1 | next c | left 4",
            @"5 c | parent \a\b | previous b | open a,b | parsed 2 | next d | left 3",
            @"7 d | parent \a | previous c | open a,b,c | parsed 3 | next ! note | left 2",
            @"8 ! note | parent \ | previous d | open a,d | parsed 4 | next e | left 1",
            @"9 e | parent \ | previous d | open a,d | parsed 5 | next  | left 0"
        }));
    }

    [Test(Description = "Each fixup sees the changes of the ones before it")]
    public void FixupOrder01()
    {
        var firstFixup = new TestFixup(line =>
        {
            if (line.Command == "a")
                line.Replace("b");
        }, configuration => configuration.TryAdd("d"));

        var secondFixup = new TestFixup(line =>
        {
            if (line.Command == "b")
                line.Replace("c");
        }, configuration => configuration.TryRemove("d"));

        var configuration = ParseWithFixups("a\n", firstFixup, secondFixup);

        Assert.That(configuration.ToString(), Is.EqualTo("c" + Environment.NewLine));
        Assert.That(configuration.AppliedFixups.Select(item => (item.Fixup, item.Description)), Is.EqualTo(new[]
        {
            ((ConfigurationFixup)firstFixup, "changed to 'b'"),
            (secondFixup, "changed to 'c'"),
            (firstFixup, @"added \d"),
            (secondFixup, @"removed \d")
        }));
    }

    [Test(Description = "The changes to the whole configuration are recorded without any help from the fixup")]
    public void FixupParsed01()
    {
        var fixup = new TestFixup(onParsed: configuration =>
        {
            configuration["interface Ethernet1/1"].Remove("shutdown");
            configuration.Remove("vlan 10");
        });

        var configuration = ParseWithFixups("interface Ethernet1/1\n shutdown\n mtu 9216\nvlan 10\n name test\n", fixup);

        Assert.That(configuration.AppliedFixups.Select(item => item.ToString()), Is.EqualTo(new[] { @"TestFixup: removed \interface Ethernet1/1\shutdown", @"TestFixup: removed \vlan 10" }));
        Assert.That(configuration.AppliedFixups, Is.All.Matches<AppliedFixup>(item => item.Line == null));
    }

    [Test(Description = "A change of the order is also recorded")]
    public void FixupParsed02()
    {
        var fixup = new TestFixup(onParsed: configuration =>
        {
            var section = configuration["b"];
            section.RemoveSelf();
            configuration.AddFirst(section);
        });

        var configuration = ParseWithFixups("a\nb\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("b\na\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration.AppliedFixups.Single().Description, Is.EqualTo("changed the order of the commands"));
    }

    [Test(Description = "Fixups work together with the other options")]
    public void FixupOptions01()
    {
        var options = new ConfigurationOptions
        {
            RemoveComments = true,
            SectionFactories = [InterfaceSection.TryCreate],
            Fixups = [new TestFixup(line =>
            {
                if (line.Command == "! interface Ethernet1/2")
                    line.Replace("interface Ethernet1/2");
            })]
        };

        var configuration = ConfigurationSection.Parse("! note\ninterface Ethernet1/1\n! interface Ethernet1/2\n", options);

        Assert.That(configuration.OfType<InterfaceSection>().Select(section => section.Name), Is.EqualTo(new[] { "Ethernet1/1", "Ethernet1/2" }));
        Assert.That(configuration, Has.Count.EqualTo(2));
    }

    [Test(Description = "A block that moved ends when one of its lines is moved out of it")]
    public void FixupMove08()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command.StartsWith("class ") && line.PreviousSection?.BaseCommand is { } section && section.Command.StartsWith("policy-map "))
                line.MoveUnder(section, line.Source.IndentionLevel == 0);
        });

        // only the first class is at the wrong level, but the second one looks like its child
        var configuration = ParseWithFixups("policy-map A\nclass X\n police 1\n class Y\n  police 2\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("policy-map A\n class X\n  police 1\n class Y\n  police 2\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A line that is moved lines up with the last child when the children are uneven")]
    public void FixupMove09()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "d")
                line.MoveUnder(line.FindOpen("a")!);
        });

        var configuration = ParseWithFixups("a\n   b\n  c\nd\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("a\n   b\n  c\n  d\n".Replace("\n", Environment.NewLine)));
        Assert.That(ConfigurationSection.Parse(configuration.ToString())["a"], Has.Count.EqualTo(3));

        // a line that is inserted at the top level closes the section
        var insertFixup = new TestFixup(line =>
        {
            if (line.Command != "d")
                return;

            line.InsertBefore("c");
            line.MoveUnder(line.Root["a"]);
        });

        Assert.Throws<InvalidOperationException>(() => ParseWithFixups("a\n   b\n  c\nd\n", insertFixup));
    }

    [Test(Description = "The lines at the wrong level do not change the number of spaces that is used for each level")]
    public void FixupMove10()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command.StartsWith("class ") && line.PreviousSection?.BaseCommand is { } section && section.Command.StartsWith("policy-map "))
                line.MoveUnder(section);
        });

        var configuration = ParseWithFixups("policy-map A\nclass X\n  police 1\nclass Y\n  police 2\ninterface Ethernet1/1\n shutdown\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("policy-map A\n class X\n  police 1\n class Y\n  police 2\ninterface Ethernet1/1\n shutdown\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A comment does not have children, so the commands after it belong to the section before it")]
    public void Comment01()
    {
        var text = """
            !
            router bgp 1
             address-family ipv4
            ! not indented
              network 10.0.0.0
            # not indented
             exit-address-family
             !
             address-family ipv6
             exit-address-family
            !
            interface Ethernet1/1
            !
             shutdown
            !
            end

            """;

        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration.Contains("router bgp 1", "address-family ipv4", "network 10.0.0.0"), Is.True);
        Assert.That(configuration.Contains("interface Ethernet1/1", "shutdown"), Is.True);
        Assert.That(configuration.Select(section => section.Command), Is.EqualTo(new[] { "!", "router bgp 1", "!", "interface Ethernet1/1", "!", "end" }));
        Assert.That(configuration.Descendants().Where(section => section.IsComment).Select(section => section.Count), Is.All.EqualTo(0));

        // the comments are written the same way
        Assert.That(configuration.ToString(), Is.EqualTo(text));
        Assert.That(configuration.CloneSelf(configuration).ToString(), Is.EqualTo(text));

        // and do not change how new commands line up
        configuration["interface Ethernet1/1"].Add("mtu 9216");
        Assert.That(configuration["interface Ethernet1/1"].ToString(), Is.EqualTo("interface Ethernet1/1\n!\n shutdown\n mtu 9216\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The whole configuration can be indented more than its comments")]
    public void Comment02()
    {
        var configuration = ConfigurationSection.Parse("!\n  interface Ethernet1/1\n    shutdown\n!\n  hostname test\n");

        Assert.That(configuration.Select(section => section.Command), Is.EqualTo(new[] { "!", "interface Ethernet1/1", "!", "hostname test" }));
        Assert.That(configuration.Contains("interface Ethernet1/1", "shutdown"), Is.True);
    }

    [Test(Description = "The commands after a comment are compared")]
    public void Comment03()
    {
        var first = ConfigurationSection.Parse("interface Ethernet1/1\n!\n shutdown\n");
        var second = ConfigurationSection.Parse("interface Ethernet1/1\n!\n no shutdown\n");

        Assert.That(ConfigurationSection.Compare(first, second).Differences().ToString(), Is.EqualTo("  interface Ethernet1/1\n<  shutdown\n>  no shutdown\n".Replace("\n", Environment.NewLine)));
    }

    [Test]
    public void Comment04()
    {
        var configuration = ConfigurationSection.Parse("! note\nvlan 10\n name test\n");

        Assert.Throws<InvalidOperationException>(() => configuration["! note"].Add("shutdown"));
        Assert.Throws<InvalidOperationException>(() => configuration["! note"].Add(configuration["vlan 10"]));
        Assert.Throws<InvalidOperationException>(() => configuration["vlan 10"].Replace("! vlan 10", keepChildren: true));
        Assert.That(configuration.ToString(), Is.EqualTo("! note\nvlan 10\n name test\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A fixup can change a comment to a command, which gets the lines below it")]
    public void Comment05()
    {
        var uncomment = new TestFixup(line =>
        {
            if (line.Command == "! interface Ethernet1/2")
                line.Replace("interface Ethernet1/2");
        });

        var configuration = ParseWithFixups("interface Ethernet1/1\n mtu 9216\n! interface Ethernet1/2\n shutdown\n", uncomment);
        Assert.That(configuration.Contains("interface Ethernet1/2", "shutdown"), Is.True);

        Assert.Throws<ArgumentException>(() => ParseWithFixups("vlan 10\n", new TestFixup(line => line.Replace("! vlan 10"))));
    }

    [TestCase(" shutdown")]
    [TestCase("\tshutdown")]
    [TestCase("\nshutdown")]
    [TestCase("interface Ethernet1/2\n shutdown")]
    [TestCase("banner motd ^\n never closed")]
    [TestCase("banner motd ^\n text\n^\nvlan 10")]
    [TestCase("banner motd ^text^\nvlan 10")]
    public void AddInvalid01(string command)
    {
        var configuration = ConfigurationSection.Parse("interface Ethernet1/1\n mtu 9216\n");
        var text = configuration.ToString();

        Assert.Throws<ArgumentException>(() => configuration.Add(command));
        Assert.Throws<ArgumentException>(() => configuration.GetOrAdd(command));
        Assert.Throws<ArgumentException>(() => configuration.TryAdd(command));
        Assert.Throws<ArgumentException>(() => configuration["interface Ethernet1/1"].AddBeforeSelf(command));
        Assert.Throws<ArgumentException>(() => configuration["interface Ethernet1/1"].Replace(command));
        Assert.Throws<ArgumentException>(() => configuration["interface Ethernet1/1"]["mtu 9216"].Replace(command));
        Assert.That(configuration.ToString(), Is.EqualTo(text));
    }

    [TestCase("banner motd ^C\n   centered text\n\n  end\n^C")]
    [TestCase("banner motd ^C\n   centered text ^C\n")]
    [TestCase("macro name TEST\n interface $port\n  shutdown\n@")]
    public void AddText01(string command)
    {
        var configuration = ConfigurationSection.Parse("vlan 10\n name test\nend\n");
        var section = configuration.Add(command);

        Assert.That(section.Line, Is.EqualTo(command.TrimEnd().Replace("\n", Environment.NewLine)));
        Assert.That(configuration.GetOrAdd(command), Is.SameAs(section));
        Assert.That(ConfigurationSection.Parse(configuration.ToString()).Select(item => item.Line), Is.EqualTo(configuration.Select(item => item.Line!.Replace("^C", "^"))));

        // the text is only recognized at the top level
        Assert.Throws<ArgumentException>(() => configuration["vlan 10"].Add(command));
    }

    [Test(Description = "The whitespace after a command does not mean anything")]
    public void AddWhitespace01()
    {
        var configuration = new ConfigurationSection();

        Assert.That(configuration.Add("vlan 10 \t\r\n").Line, Is.EqualTo("vlan 10"));
        Assert.That(configuration.TryAdd("vlan 10 "), Is.False);
    }

    [Test(Description = "A copy that was not added does not use the list of its new parent")]
    public void RangeSection03()
    {
        var configuration = ConfigurationSection.Parse("interface Ethernet1/1\n switchport trunk allowed vlan 10\ninterface Ethernet1/2\n switchport trunk allowed vlan 20\n", SpecializedOptions);
        var text = configuration.ToString();
        var copy = (RangeSection)configuration[0][0].CloneSelf(configuration[1]);

        Assert.That(copy.Numbers, Is.EqualTo(new[] { 10 }));
        copy.Update(new[] { 30 });
        Assert.That(copy.Numbers, Is.EqualTo(new[] { 30 }));
        Assert.Throws<InvalidOperationException>(() => copy.Update(Enumerable.Range(1, 100).Select(number => number * 2)));
        Assert.That(configuration.ToString(), Is.EqualTo(text));
    }

    [Test(Description = "The text of a certificate is not a list of commands")]
    public void ComparePatchCertificate01()
    {
        var first = ConfigurationSection.Parse("crypto pki certificate chain TEST\n certificate 01\n  30820001 AAAA0001\n  30820002 AAAA0002\n  \tquit\n certificate ca 02\n  30820003 AAAA0003\n  \tquit\n");
        var second = ConfigurationSection.Parse("crypto pki certificate chain TEST\n certificate 01\n  30820001 AAAA0001\n  BB820009 AAAA0009\n  30820002 AAAA0002\n  \tquit\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().ToString(), Is.EqualTo("""
              crypto pki certificate chain TEST
            <  no certificate ca 02
            <  no certificate 01
              crypto pki certificate chain TEST
            >  certificate 01
            >   30820001 AAAA0001
            >   BB820009 AAAA0009
            >   30820002 AAAA0002
            >   quit

            """));

        Assert.That(ConfigurationSection.Compare(first, ConfigurationSection.Parse("")).Patch().ToString(), Is.EqualTo("""
            < crypto pki certificate chain TEST
            <  no certificate ca 02
            <  no certificate 01
            < no crypto pki certificate chain TEST

            """));

        Assert.That(ConfigurationSection.Compare(first, first).Patch().Section, Is.Empty);
    }

    [TestCase("no description\n", "description test\n", "> description test\n")]
    [TestCase("no ip redirects\n", "ip redirects-other\n", "< ip redirects\n> ip redirects-other\n")]
    [TestCase("no logging console\n", "logging console\n", "> logging console\n")]
    [TestCase("banner motd ^C\nhello\n^C\n", "", "< no banner motd\n")]
    public void ComparePatchRemoval01(string first, string second, string expected)
    {
        var patch = ConfigurationSection.Compare(ConfigurationSection.Parse(first), ConfigurationSection.Parse(second)).Patch();

        Assert.That(patch.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
    }

    [TestCase("Switch#show running-config\nBuilding configuration...\n\nCurrent configuration : 1234 bytes\n!\nversion 15.2\nend\n\nSwitch#")]
    [TestCase("Switch(config)#do sh run\n!\nversion 15.2\n\nSwitch(config)# \n")]
    [TestCase("switch-1> more system:running-config\n!\nversion 15.2\nswitch-1>")]
    public void ParseHeader03(string text)
    {
        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration.Where(section => section.Command != "end").Select(section => section.Command), Is.EqualTo(new[] { "!", "version 15.2" }));
    }

    [Test(Description = "Only the first and last line can be a prompt")]
    public void ParseHeader04()
    {
        var configuration = ConfigurationSection.Parse("hostname a\nb#\nc#show d\nvlan 10\n");

        Assert.That(configuration, Has.Count.EqualTo(4));
    }

    [TestCase(-1)]
    [TestCase(2)]
    public void InsertInvalid01(int index)
    {
        var configuration = ConfigurationSection.Parse("a\n");

        Assert.Throws<ArgumentOutOfRangeException>(() => configuration.Insert(index, ConfigurationSection.Parse("b\nend\n")));
        Assert.Throws<ArgumentOutOfRangeException>(() => configuration.Insert(index, "b"));
        Assert.That(configuration.ToString(), Is.EqualTo("a" + Environment.NewLine));
    }

    [Test(Description = "Changes to comments, banners, and the order are recorded together with the other changes")]
    public void FixupParsed03()
    {
        var fixup = new TestFixup(onParsed: configuration =>
        {
            configuration.Remove("! note");
            configuration["banner motd ^"].Replace("banner motd ^\nnew\n^");
            configuration["c"].AddBeforeSelf("b").AddFirst("b.1");
            configuration.AddFirst(configuration["c"].RemoveSelf()["a"]);
            configuration.Last(section => section.Command == "a").RemoveSelf();
            configuration.AddFirst("c");
        });

        var configuration = ParseWithFixups("! note\nx\na\nbanner motd ^\nold\n^\nc\n", fixup);

        Assert.That(configuration.AppliedFixups.Select(item => item.Description), Is.EqualTo(new[]
        {
            @"removed \! note",
            @"removed \banner motd ^",
            @"added \banner motd ^",
            @"added \b",
            "changed the order of the commands"
        }));
    }

    [TestCase("aaa authentication banner ^C")]
    [TestCase("aaa authentication fail-message ^C")]
    [TestCase("menu TEST title ^C")]
    [TestCase("ip admission auth-proxy-banner http ^C")]
    [TestCase("banner\tmotd ^C")]
    [TestCase("aaa authentication banner \u0003")]
    public void Text01(string command)
    {
        var delimiter = command.EndsWith("^C") ? "^C" : "\u0003";
        var text = $"hostname a\n{command}\n  line one\nend\nshutdown\n{delimiter}\nvlan 10\nend\n".Replace("\n", Environment.NewLine);
        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration.Select(section => section.Command), Is.EqualTo(new[] { "hostname a", command, "vlan 10", "end" }));
        Assert.That(configuration.ToString(), Is.EqualTo(text.Replace(delimiter, "^")));
        Assert.That(ConfigurationSection.Compare(configuration, ConfigurationSection.Parse(configuration.ToString())).Differences().Section, Is.Empty);
        Assert.That(configuration.TryAdd(configuration[1].Line!), Is.False);

        var patch = ConfigurationSection.Compare(configuration, ConfigurationSection.Parse("hostname a\nvlan 10\nend\n")).Patch();
        Assert.That(patch.Section.Single().Command, Does.StartWith($"no {command[..^(delimiter.Length + 1)]}"));
    }

    [Test(Description = "Some commands in a section also have text")]
    public void Text02()
    {
        var text = """
            parameter-map type webauth global
             banner text ^C
            line one
            end
            ^C
             timeout init-state sec 60
            crypto isakmp client configuration group TEST
             banner ^C   one line ^C
             key test
            parameter-map type webauth other
             banner file bootflash:banner.txt
             type webauth
            end

            """;

        var configuration = ConfigurationSection.Parse(text);

        Assert.That(configuration.ToString(), Is.EqualTo(text.Replace("^C", "^")));
        Assert.That(ConfigurationSection.Parse(configuration.ToString()).ToString(), Is.EqualTo(configuration.ToString()));
        Assert.That(configuration.Select(section => section.Count), Is.EqualTo(new[] { 2, 2, 2, 0 }));

        var section = new ConfigurationSection().Add("parameter-map type webauth global");
        Assert.That(section.Add(configuration[0][0].Line!).Line, Is.EqualTo(configuration[0][0].Line));
    }

    [Test(Description = "A regular expression that looks like a delimiter does not start any text")]
    public void Text03()
    {
        var configuration = ConfigurationSection.Parse("event manager applet TEST\n action 1 regexp ^Cisco $line\nbanner motd ^C\ntext\n^C\n");

        Assert.That(configuration, Has.Count.EqualTo(2));
    }

    [TestCase("a\nend\n", "b\nend\n", "a\nb\nend\n")]
    [TestCase("a\nend\n", "end\n", "a\nend\n")]
    [TestCase("a\nend\n", "b\n", "a\nb\n")]
    [TestCase("end\n", "end\n", "end\n")]
    public void ReplaceEnd03(string text, string replacement, string expected)
    {
        var configuration = ConfigurationSection.Parse(text);
        var newSection = configuration["end"].Replace(ConfigurationSection.Parse(replacement));

        Assert.That(configuration.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
        Assert.That(newSection.Command, Is.EqualTo(replacement.Split('\n')[0]));
    }

    [Test(Description = "NX-OS writes the end of a command in upper case")]
    public async Task CommandSyntax03()
    {
        var explorer = new CommandSyntaxExplorer((_, _) => Task.FromResult("  <CR>\r\n"));

        Assert.That((await explorer.ExploreAsync("shutdown")).GetCommands(), Is.EqualTo(new[] { "shutdown" }));
    }

    [Test(Description = "A command is not left out when the device does not accept the sample of a value")]
    public async Task CommandSyntax04()
    {
        var explorer = new CommandSyntaxExplorer((command, _) => Task.FromResult(command == "interface GigabitEthernet " ? "  <0-9>  Interface number\r\n" : "% Unrecognized command\r\n"));

        Assert.That((await explorer.ExploreAsync("interface GigabitEthernet")).GetCommands(), Is.EqualTo(new[] { "interface GigabitEthernet <0-9> ..." }));
    }

    [Test(Description = "The entries of an access list are in the right order when the access lists are compared directly")]
    public void ComparePatchDirect01()
    {
        var first = ConfigurationSection.Parse("ip access-list extended TEST\n permit ip host 1.1.1.1 any\n deny ip any any\n");
        var second = ConfigurationSection.Parse("ip access-list extended TEST\n permit ip host 1.1.1.1 any\n permit ip host 2.2.2.2 any\n deny ip any any\n");

        Assert.That(ConfigurationSection.Compare(first[0], second[0]).Patch().ToString(), Is.EqualTo("""
            < no deny ip any any
            > permit ip host 2.2.2.2 any
            > deny ip any any

            """));
    }

    [Test]
    public void ComparePatchDirect02()
    {
        var first = ConfigurationSection.Parse("crypto pki certificate chain TEST\n certificate 01\n  30820001 AAAA0001\n  30820002 AAAA0002\n  \tquit\n");
        var second = ConfigurationSection.Parse("crypto pki certificate chain TEST\n certificate 01\n  30820001 AAAA0001\n  30820003 AAAA0003\n  \tquit\n");

        Assert.That(ConfigurationSection.Compare(first[0][0], second[0][0]).Patch().ToString(), Is.EqualTo("""
            > 30820001 AAAA0001
            > 30820003 AAAA0003
            > quit

            """));
        Assert.That(ConfigurationSection.Compare(first[0][0], first[0][0]).Patch().Section, Is.Empty);
    }

    [TestCase("ip as-path access-list 1", "deny _65000_", "permit .*")]
    [TestCase("ip community-list 1", "deny 65000:1", "permit internet")]
    [TestCase("ip community-list standard TEST", "deny 65000:1", "permit internet")]
    [TestCase("ip community-list expanded TEST", "deny 65000:.*", "permit .*")]
    [TestCase("ip extcommunity-list 1", "deny rt 65000:1", "permit rt 65000:2")]
    public void CompareOrderedList01(string list, string deny, string permit)
    {
        var denyFirst = ConfigurationSection.Parse($"{list} {deny}\n{list} {permit}\n{list}0 {permit}\n");
        var permitFirst = ConfigurationSection.Parse($"{list} {permit}\n{list} {deny}\n{list}0 {permit}\n");
        var permitOnly = ConfigurationSection.Parse($"{list} {permit}\n{list}0 {permit}\n");

        Assert.That(ConfigurationSection.Compare(denyFirst, denyFirst).Differences().Section, Is.Empty);
        Assert.That(ConfigurationSection.Compare(denyFirst, permitFirst).Differences().Section, Is.Not.Empty);

        // the permit entry has to be after the new entry
        Assert.That(ConfigurationSection.Compare(permitOnly, denyFirst).Patch().ToString(), Is.EqualTo($"< no {list} {permit}\n> {list} {deny}\n> {list} {permit}\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("ipv6 access-list TEST\n sequence 10 permit ipv6 any any\n sequence 20 deny ipv6 any any\n", "ipv6 access-list TEST\n sequence 20 deny ipv6 any any\n sequence 10 permit ipv6 any any\n")]
    [TestCase("ip as-path access-list TEST seq 5 permit \"1\"\nip as-path access-list TEST seq 10 deny \"2\"\n", "ip as-path access-list TEST seq 10 deny \"2\"\nip as-path access-list TEST seq 5 permit \"1\"\n")]
    [TestCase("ip community-list standard TEST seq 10 permit 1:1\nip community-list standard TEST seq 20 deny 2:2\n", "ip community-list standard TEST seq 20 deny 2:2\nip community-list standard TEST seq 10 permit 1:1\n")]
    public void CompareSequenceNumbers01(string first, string second)
    {
        var comparison = ConfigurationSection.Compare(ConfigurationSection.Parse(first), ConfigurationSection.Parse(second));

        Assert.That(comparison.Differences().Section, Is.Empty);
        Assert.That(comparison.Patch().Section, Is.Empty);
    }

    [Test(Description = "Only the classes of a policy map are ordered, and the default class is always last")]
    public void ComparePatchPolicyMap01()
    {
        var first = ConfigurationSection.Parse("policy-map TEST\n class A\n  priority\n class class-default\n  fair-queue\n");
        var second = ConfigurationSection.Parse("policy-map TEST\n description test\n class A\n  priority\n class B\n  drop\n class class-default\n  fair-queue\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().ToString(), Is.EqualTo("""
              policy-map TEST
            >  description test
            >  class B
            >   drop

            """));
    }

    [Test(Description = "The whole header of a capture is skipped")]
    public void ParseHeader05()
    {
        var configuration = ConfigurationSection.Parse("\uFEFFswitch-1#show running-config\nLoad for five secs: 1%/0%; one minute: 2%; five minutes: 2%\nTime source is NTP, 10:11:12.123 UTC Tue Jan 2 2024\n\nBuilding configuration...\n\nCurrent configuration : 1234 bytes\n!\nhostname test\nend\n");

        Assert.That(configuration.Select(section => section.Command), Is.EqualTo(new[] { "!", "hostname test", "end" }));
        Assert.That(ConfigurationSection.Parse("\uFEFFhostname test\n")[0].Command, Is.EqualTo("hostname test"));
    }

    [Test]
    public void ParseCarriageReturn01()
    {
        var configuration = ConfigurationSection.Parse("interface Ethernet1/1\r shutdown\rend\r");

        Assert.That(configuration.ToString(), Is.EqualTo("interface Ethernet1/1\n shutdown\nend\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The top level is not always at the start of the line")]
    public void FixupMoveUnder20()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "hostname test")
                line.MoveUnder(line.Root);
        });

        var configuration = ParseWithFixups("  vlan 10\n    hostname test\n  vlan 20\n    name test\n", fixup);

        Assert.That(configuration.Select(section => section.Command), Is.EqualTo(new[] { "vlan 10", "hostname test", "vlan 20" }));
        Assert.That(configuration.Contains("vlan 20", "name test"), Is.True);
    }

    [TestCase("banner motd ^C\nhello there\nend\n^C\n")]
    [TestCase("banner motd ^C one line ^C\n")]
    [TestCase("macro name TEST\nshutdown\nend\n@\n")]
    public void FixupRemoveText01(string banner)
    {
        var text = $"hostname a\n{banner}vlan 10\nend\n";
        var command = banner.Split('\n')[0];

        var remove = new TestFixup(line => { if (line.Command == command) line.Remove(); });
        Assert.That(ParseWithFixups(text, remove).Select(section => section.Line), Is.EqualTo(new[] { "hostname a", "vlan 10", "end" }));

        var replace = new TestFixup(line => { if (line.Command == command) line.Replace("ip routing"); });
        Assert.That(ParseWithFixups(text, replace).Select(section => section.Line), Is.EqualTo(new[] { "hostname a", "ip routing", "vlan 10", "end" }));
    }

    [TestCase(false, "interface A\n mtu 9216\n shutdown\n! note\n  nested\n certificate 01\n  30820001\n  \tquit\nvlan 10\n name test\n", 1)]
    [TestCase(true, "interface A\n mtu 9216\nvlan 10\n name test\n", 1)]
    public void FixupRemoveChildren01(bool withChildren, string expected, int changeCount)
    {
        var lineCount = 0;
        var fixup = new TestFixup(line =>
        {
            lineCount++;

            if (line.Command == "interface B")
                line.Remove(withChildren);
        });

        var configuration = ParseWithFixups("interface A\n mtu 9216\ninterface B\n shutdown\n! note\n  nested\n certificate 01\n  30820001\n  \tquit\nvlan 10\n name test\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo(ConfigurationSection.Parse(expected).ToString()));
        Assert.That(configuration.AppliedFixups, Has.Count.EqualTo(changeCount));
        Assert.That(lineCount, Is.EqualTo(withChildren ? 5 : 11));
    }

    [TestCase(true, true)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public void FixupMoveTwice01(bool isFirstWithChildren, bool isSecondWithChildren)
    {
        var first = new TestFixup(line =>
        {
            if (line.Command == "class A")
                line.MoveUnder(line.FindOpen("b")!, isFirstWithChildren);
        });

        var second = new TestFixup(line =>
        {
            if (line.Command == "class A")
                line.MoveUnder(line.FindOpen("a")!, isSecondWithChildren);
        });

        var configuration = ParseWithFixups("a\n b\n  c\nclass A\n police\n  drop\nvlan 10\n name test\n", first, second);

        Assert.That(configuration.ToString(), Is.EqualTo("a\n b\n  c\n class A\n  police\n   drop\nvlan 10\n name test\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The text of banners and certificates, and commands that are nested, do not change the indention of the configuration")]
    [TestCase("banner motd ^C\n        text\n        text\n        text\n^C\nvlan 10\n name test\n")]
    [TestCase("crypto pki certificate chain TEST\n certificate 01\n    30820001\n    30820002\n    30820003\n  \tquit\n")]
    [TestCase("router bgp 1\n address-family ipv4\n  network 1.0.0.0\n  network 2.0.0.0\n  network 3.0.0.0\n  network 4.0.0.0\n  network 5.0.0.0\n  network 6.0.0.0\n  network 7.0.0.0\n  network 8.0.0.0\n  network 9.0.0.0\n  network 10.0.0.0\n")]
    public void FixupIndention20(string text)
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "shutdown")
                line.MoveUnder(line.PreviousSection!);
        });

        var configuration = ParseWithFixups(text + "interface A\nshutdown\n", fixup);

        Assert.That(configuration["interface A"].ToString(), Is.EqualTo("interface A\n shutdown\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The section factories are also used for sections that are copied from another configuration")]
    public void SectionFactoryCopy01()
    {
        var source = ConfigurationSection.Parse("interface A\n   switchport trunk allowed vlan 10\n    uneven\nvlan 10\nend\n");
        var destination = new ConfigurationSection(SpecializedOptions);

        var addedSection = destination.Add(source["interface A"]);
        Assert.That(addedSection, Is.TypeOf<InterfaceSection>());
        Assert.That(addedSection, Is.SameAs(destination[0]));
        Assert.That(destination.Descendants().OfType<RangeSection>().Single().Numbers, Is.EqualTo(new[] { 10 }));
        Assert.That(destination.Descendants().All(section => section.Parent!.IndexOf(section) >= 0), Is.True);
        Assert.That(destination.ToString(), Is.EqualTo(source["interface A"].ToString()));

        // the source does not change
        Assert.That(source["interface A"], Is.TypeOf<ConfigurationSection>());

        destination.Clear();
        destination.AddWithAncestors(source["interface A"]["switchport trunk allowed vlan 10"]);
        Assert.That(destination.Descendants().Select(section => section.GetType()), Is.EqualTo(new[] { typeof(InterfaceSection), typeof(RangeSection), typeof(ConfigurationSection) }));

        destination.Clear();
        destination.Add(source);
        Assert.That(destination.ToString(), Is.EqualTo(source.ToString()));
        Assert.That(destination.Add("interface B"), Is.TypeOf<InterfaceSection>());
        Assert.That(destination["vlan 10"].Replace(source["interface A"]), Is.TypeOf<InterfaceSection>());
    }

    private class TaggedSection(string line) : ConfigurationSection(line)
    {
        public List<string> Tags { get; private set; } = new();

        protected override void OnCopied()
        {
            Tags = new List<string>(Tags);
        }
    }

    [Test(Description = "The copy of a specialized section does not have to share its objects")]
    public void SectionFactoryCopy02()
    {
        var configuration = ConfigurationSection.Parse("vlan 10\n name test\n", new ConfigurationOptions { SectionFactories = [(_, line) => line.StartsWith("vlan ") ? new TaggedSection(line) : null] });
        var original = (TaggedSection)configuration[0];
        original.Tags.Add("first");

        var copy = (TaggedSection)configuration.Add(original);
        copy.Tags.Add("second");

        Assert.That(original.Tags, Is.EqualTo(new[] { "first" }));
        Assert.That(copy.Tags, Is.EqualTo(new[] { "first", "second" }));
    }

    [Test(Description = "The value of the description is the same after the configuration is parsed again")]
    public void InterfaceSectionDescription02()
    {
        var configuration = ConfigurationSection.Parse("interface Ethernet1/1\n", SpecializedOptions);
        var section = (InterfaceSection)configuration[0];
        section.Description = " test ";

        Assert.That(((InterfaceSection)ConfigurationSection.Parse(configuration.ToString(), SpecializedOptions)[0]).Description, Is.EqualTo(section.Description));
    }

    [Test(Description = "Comments stay in order, even if the second one is indented more")]
    public void Comment06()
    {
        var configuration = ConfigurationSection.Parse("a\n b\n! one\n  ! two\nc\n");

        Assert.That(configuration.Descendants().Select(section => section.Path), Is.EqualTo(new[] { @"\a", @"\a\b", @"\! one", @"\! two", @"\c" }));
    }

    [Test(Description = "A comment stays in its section when the command after it is removed")]
    public void Comment07()
    {
        var configuration = ConfigurationSection.Parse("interface A\n mtu 9216\n! note\n shutdown\nvlan 10\n");
        configuration["interface A"].Remove("shutdown");

        Assert.That(configuration.ToString(), Is.EqualTo("interface A\n mtu 9216\n ! note\nvlan 10\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A comment without any indention is not part of the block around it")]
    public void FixupUncomment20()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "class A")
                line.MoveUnder(line.FindOpen("policy-map TEST")!, withChildren: true);
            else if (line.Command == "! interface A")
                line.Replace("interface A");
        });

        var configuration = ParseWithFixups("policy-map TEST\n description test\n    note\n     class A\n      police\n! interface A\n      shutdown\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("policy-map TEST\n description test\n    note\n class A\n  police\ninterface A\n      shutdown\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A new line does not line up with a comment")]
    public void FixupInsert20()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "shutdown")
                line.InsertBefore("no switchport");
        });

        var configuration = ParseWithFixups("interface A\n ! note\n   shutdown\n", fixup);

        Assert.That(configuration["interface A"].Select(section => section.Command), Is.EqualTo(new[] { "! note", "no switchport", "shutdown" }));
        Assert.That(ConfigurationSection.Parse(configuration.ToString())["interface A"], Has.Count.EqualTo(3));
    }

    [Test(Description = "The comment after a line that was changed to a command can belong to it")]
    public void FixupUncomment21()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "! interface B")
                line.Replace("interface B");
        });

        var configuration = ParseWithFixups("interface A\n ! interface B\n  ! note\nvlan 10\n", fixup);

        Assert.That(configuration.Descendants().Select(section => section.Path), Is.EqualTo(new[] { @"\interface A", @"\interface A\interface B", @"\interface A\interface B\! note", @"\vlan 10" }));
    }

    [Test(Description = "The comment after a comment that was moved stays after it")]
    public void FixupUncomment22()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "! one")
                line.MoveUnder(line.InsertBefore("interface B"));
        });

        var configuration = ParseWithFixups("interface A\n shutdown\n ! one\n    ! two\nvlan 10\n", fixup);

        Assert.That(ConfigurationSection.Parse(configuration.ToString()).Descendants().Select(section => section.Path), Is.EqualTo(configuration.Descendants().Select(section => section.Path)));
    }

    [TestCase("  ")]
    [TestCase("    ")]
    [TestCase("\t")]
    public void FirstChildIndention01(string step)
    {
        var configuration = ConfigurationSection.Parse($"crypto pki certificate chain TEST\n{step}certificate 01\n  30820001\n  \tquit\ninterface A\n{step}mtu 9216\ninterface B\nrouter bgp 1\n{step}address-family ipv4\n{step}{step}network 10.0.0.0\n");

        configuration["interface B"].Add("shutdown");
        configuration.Add("interface C").Add("nested").Add("command");
        configuration.Add("interface D").Add(ConfigurationSection.Parse("shutdown\n")[0]);

        Assert.That(configuration["interface B"].ToString(), Is.EqualTo($"interface B\n{step}shutdown\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration["interface C"].ToString(), Is.EqualTo($"interface C\n{step}nested\n{step}{step}command\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration["interface D"].ToString(), Is.EqualTo($"interface D\n{step}shutdown\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The indention of a new section can still be set, and is used for the sections after it")]
    public void FirstChildIndention02()
    {
        var configuration = new ConfigurationSection();
        configuration.Add("interface A").Add("shutdown");
        Assert.That(configuration.Add("interface B").AdditionalChildIndention, Is.EqualTo(0));

        foreach (var section in configuration)
            section.AdditionalChildIndention = 2;

        configuration["interface B"].Add("shutdown");
        configuration.Add("interface C").Add("shutdown");

        Assert.That(configuration.ToString(), Is.EqualTo("interface A\n   shutdown\ninterface B\n   shutdown\ninterface C\n   shutdown\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A comment lines up with the command that a fixup inserts before it")]
    public void FixupInsert21()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "! two")
                line.InsertBefore("shutdown");
        });

        var configuration = ParseWithFixups("interface A\n ! one\n   ! two\nvlan 10\n", fixup);

        Assert.That(configuration.ToString(), Is.EqualTo("interface A\n ! one\n shutdown\n ! two\nvlan 10\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("banner motd ^C\nAuthorized\n^C", "banner motd #\nAuthorized\n#")]
    [TestCase("banner motd ^CAuthorized^C", "banner motd #Authorized#")]
    [TestCase("banner motd ^CCisco^C", "banner motd ^Cisco^")]
    [TestCase("banner motd ^CAuthorized\n  text ^C", "banner motd \u0003Authorized\n  text \u0003")]
    public void CompareDelimiter01(string first, string second)
    {
        var comparison = ConfigurationSection.Compare(ConfigurationSection.Parse(first), ConfigurationSection.Parse(second));

        Assert.That(comparison.Differences().Section, Is.Empty);
        Assert.That(comparison.Patch().Section, Is.Empty);
    }

    [Test(Description = "A banner that was pasted with ^C has an additional C")]
    public void CompareDelimiter02()
    {
        var comparison = ConfigurationSection.Compare(ConfigurationSection.Parse("banner motd ^CC\nAuthorized\n^C\n"), ConfigurationSection.Parse("banner motd ^C\nAuthorized\n^C\n"));

        Assert.That(comparison.Patch().ToString(), Is.EqualTo("< no banner motd\n> banner motd ^\n> Authorized\n> ^\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("banner motd ^CAuthorized^C", "banner motd ^Authorized^")]
    [TestCase("banner motd ^Citation^", "banner motd ^Citation^")]
    [TestCase("banner motd \u0003Contact #noc\n\u0003", "banner motd @Contact #noc\n@")]
    [TestCase("banner motd ^C^@*+=/:,#-^C", "banner motd ^C^@*+=/:,#-^C")]
    [TestCase("banner motd xAuthorizedx", "banner motd xAuthorizedx")]
    [TestCase("aaa authentication banner ^C\nAuthorized\n^C", "aaa authentication banner ^\nAuthorized\n^")]
    [TestCase("parameter-map type webauth global\n banner text ^C\nAuthorized\n^C", "parameter-map type webauth global\n banner text ^\nAuthorized\n^")]
    public void ComparePatchDelimiter01(string second, string expected)
    {
        var patch = ConfigurationSection.Compare(new ConfigurationSection(), ConfigurationSection.Parse(second)).Patch();

        Assert.That(patch.Section.ToString(), Is.EqualTo($"{expected}\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("banner motd ^C\nAuthorized\n^C", "banner motd ^\nAuthorized\n^", Description = "The delimiter can be typed")]
    [TestCase("banner motd ^CC\nAuthorized\n^C", "banner motd ^\nAuthorized\n^", Description = "Pasted once")]
    [TestCase("banner motd ^CCCCC\nAuthorized\n^C", "banner motd ^\nAuthorized\n^", Description = "Pasted many times")]
    [TestCase("banner motd \u0003CC\nAuthorized\n\u0003", "banner motd ^\nAuthorized\n^")]
    [TestCase("banner motd ^CCCNA lab^C", "banner motd @CCNA lab@", Description = "The text starts with the letter")]
    [TestCase("banner motd ^CCCNA lab\nAuthorized\n^C", "banner motd @CCNA lab\nAuthorized\n@")]
    [TestCase("banner motd ^CCall noc@example.com^C", "banner motd *Call noc@example.com*")]
    [TestCase("banner motd #CC\nAuthorized\n#", "banner motd #CC\nAuthorized\n#", Description = "It was not pasted with ^C")]
    [TestCase("banner motd ^Citation^", "banner motd ^Citation^")]
    public void TextToString01(string text, string expected)
    {
        var configuration = ConfigurationSection.Parse(text + "\nvlan 10\n");

        Assert.That(configuration.ToString(), Is.EqualTo($"{expected}\nvlan 10\n".Replace("\n", Environment.NewLine)));
        Assert.That(configuration[0].ToString(), Is.EqualTo($"{expected}\n".Replace("\n", Environment.NewLine)));
        Assert.That(ConfigurationSection.Parse(configuration.ToString()).ToString(), Is.EqualTo(configuration.ToString()));
    }

    [TestCase("aaa authentication login default group tacacs+ local")]
    [TestCase("ip admission auth-proxy-banner file flash:banner.txt")]
    [TestCase("ip access-list extended TEST")]
    [TestCase("menu TEST text 1 #one")]
    [TestCase("aaa authentication banner #never closed")]
    public void Text04(string command)
    {
        Assert.That(ConfigurationSection.Parse($"{command}\nvlan 10\n"), Has.Count.EqualTo(2));
    }

    [TestCase("busy-message router1 ^C", "busy-message router1")]
    [TestCase("login-string router1 ^C", "login-string router1")]
    public void Text05(string command, string name)
    {
        var configuration = ConfigurationSection.Parse($"{command}\nend\nline two\n^C\nvlan 10\n");

        Assert.That(configuration.Select(section => section.Command), Is.EqualTo(new[] { command, "vlan 10" }));
        Assert.That(ConfigurationSection.Compare(configuration, new ConfigurationSection()).Patch().Section.Last().Command, Is.EqualTo($"no {name}"));
    }

    [Test(Description = "The messages of a line can also have more than one line")]
    public void Text06()
    {
        var configuration = ConfigurationSection.Parse("line vty 0 4\n refuse-message ^C\nThe line is busy\nend\n^C\n vacant-message ^C\nWelcome\n^C\n login local\nline vty 5 15\n vacant-message\nend\n");

        Assert.That(configuration.Select(section => section.Count), Is.EqualTo(new[] { 3, 1, 0 }));
        Assert.That(configuration.ToString(), Is.EqualTo("line vty 0 4\n refuse-message ^\nThe line is busy\nend\n^\n vacant-message ^\nWelcome\n^\n login local\nline vty 5 15\n vacant-message\nend\n".Replace("\n", Environment.NewLine)));
    }

    private const string AutoMacro = "macro auto execute TEST_EVENT  {\n if [[ $LINKUP == YES ]]\n  then conf t\n  interface $INTERFACE\n  exit\n fi\n if [[ $LINKUP == NO ]]\n  then conf t\n  exit\n fi\n end\n}\n";

    [Test(Description = "The function of an automatic macro is a single value")]
    public void Text07()
    {
        var configuration = ConfigurationSection.Parse($"{AutoMacro}macro auto trigger TEST_EVENT\n device test\n");

        Assert.That(configuration, Has.Count.EqualTo(2));
        Assert.That(configuration[0], Is.Empty);
        Assert.That(configuration.ToString(), Is.EqualTo($"{AutoMacro}macro auto trigger TEST_EVENT\n device test\n".Replace("\n", Environment.NewLine)));

        var changedConfiguration = ConfigurationSection.Parse(AutoMacro.Replace("  interface $INTERFACE\n", "  interface $INTERFACE\n  shutdown\n"));
        var patch = ConfigurationSection.Compare(ConfigurationSection.Parse(AutoMacro), changedConfiguration).Patch().Section;

        Assert.That(patch.ToString(), Is.EqualTo($"no macro auto execute TEST_EVENT{Environment.NewLine}{changedConfiguration}"));
    }

    [TestCase("macro auto execute CISCO_PHONE_EVENT builtin CISCO_PHONE_AUTO_SMARTPORT ACCESS_VLAN=10")]
    [TestCase("macro auto execute TEST_EVENT {")]
    public void Text08(string command)
    {
        Assert.That(ConfigurationSection.Parse($"{command}\nvlan 10\n"), Has.Count.EqualTo(2));
    }

    [Test(Description = "The lines of a public key are a single value, and quit belongs to it")]
    public void ComparePatchKeyString01()
    {
        var text = "crypto key pubkey-chain rsa\n named-key test signature\n  key-string\n   30820122 300D0609\n   F3020301 0001\n  quit\n named-key other\n  key-string\n   30820122 300D0609\n  quit\n";
        var first = ConfigurationSection.Parse(text);
        var second = ConfigurationSection.Parse(text.Replace("F3020301 0001", "AAAAAAAA 0001"));

        Assert.That(first.ToString(), Is.EqualTo(text.Replace("\n", Environment.NewLine)));
        Assert.That(first[0][0], Has.Count.EqualTo(1));
        Assert.That(first[0], Has.Count.EqualTo(2));
        Assert.That(ConfigurationSection.Compare(first, second).Patch().ToString(), Is.EqualTo("""
              crypto key pubkey-chain rsa
            <  no named-key test signature
              crypto key pubkey-chain rsa
            >  named-key test signature
            >   key-string
            >    30820122 300D0609
            >    AAAAAAAA 0001
            >    quit

            """));
    }

    [TestCase("key chain TEST\n key 1\n  key-string 7 0123\n key 2\n  key-string 7 4567\n")]
    [TestCase("ip sla 1\n http raw http://192.0.2.1\n http-raw-request\n  GET /index.html HTTP/1.0\\r\\n\n  \\r\\n\n  exit\nip sla schedule 1 start-time now\n")]
    public void ComparePatchKeyString02(string text)
    {
        var configuration = ConfigurationSection.Parse(text);
        var patch = ConfigurationSection.Compare(configuration, new ConfigurationSection()).Patch().Section;

        Assert.That(configuration.ToString(), Is.EqualTo(text.Replace("\n", Environment.NewLine)));
        Assert.That(patch.Descendants().Any(section => section.Command.StartsWith("no GET") || section.Command.StartsWith("no \\")), Is.False);
        Assert.That(configuration.Descendants().Count(section => section.Command.StartsWith("key-string 7")), Is.EqualTo(patch.Descendants().Count(section => section.Command.StartsWith("no key-string 7"))));
    }

    [Test(Description = "The quit command closes a certificate, no matter how it is indented")]
    public void ParseQuit01([Values(1, 2, 3, 4)] int indentionLevel)
    {
        var configuration = ConfigurationSection.Parse($"crypto pki certificate chain TEST\n  certificate 01\n   30820001\n{new string(' ', indentionLevel)}quit\n  certificate 02\n   30820002\n  \tquit\nvlan 10\n");

        Assert.That(configuration.Select(section => section.Count), Is.EqualTo(new[] { 2, 0 }));
        Assert.That(configuration[0].Select(section => section.Last().Command), Is.EqualTo(new[] { "quit", "quit" }));
        Assert.That(ConfigurationSection.Parse(configuration.ToString()).ToString(), Is.EqualTo(configuration.ToString()));
    }

    [Test]
    public void FixupInsert22()
    {
        var fixup = new TestFixup(line =>
        {
            if (line.Command == "quit")
                line.InsertBefore("30820002");
        });

        var configuration = ParseWithFixups("crypto pki certificate chain TEST\n   certificate 01\n    30820001\n quit\n", fixup);

        Assert.That(configuration[0][0].Select(section => section.Command), Is.EqualTo(new[] { "30820001", "30820002", "quit" }));
    }

    [Test(Description = "The commands that are first in a section stay before the commands that depend on them")]
    public void ComparePatchOrder01()
    {
        var first = ConfigurationSection.Parse("router bgp 65000\n address-family ipv4\n  network 10.0.0.0\n exit-address-family\nend\n");
        var second = ConfigurationSection.Parse("version 16.9\nrouter bgp 65000\n neighbor 10.0.0.1 remote-as 65001\n neighbor 10.0.0.1 description Core\n address-family ipv4\n  network 10.0.0.0\n  neighbor 10.0.0.1 activate\n exit-address-family\nend\n");

        Assert.That(ConfigurationSection.Compare(first, second).Patch().Section.ToString(), Is.EqualTo("""
            router bgp 65000
             neighbor 10.0.0.1 remote-as 65001
             neighbor 10.0.0.1 description Core
             address-family ipv4
              neighbor 10.0.0.1 activate
            version 16.9

            """));

        // the order is also correct when the sections are compared directly
        Assert.That(ConfigurationSection.Compare(first["router bgp 65000"], second["router bgp 65000"]).Patch().Section.ToString(), Is.EqualTo("""
            neighbor 10.0.0.1 remote-as 65001
            neighbor 10.0.0.1 description Core
            address-family ipv4
             neighbor 10.0.0.1 activate

            """));
    }

    /// <summary>
    ///     Calls a function for each command that a patch removes or adds, and for the patch
    /// </summary>
    private class TestPatchFixup(Action<RemovedCommand>? onRemove = null, Action<AddedCommand>? onAdd = null, Action<ComparisionContext>? onPatched = null) : PatchFixup
    {
        public override string Name => "Test";

        public override void OnRemove(RemovedCommand removed)
        {
            onRemove?.Invoke(removed);
        }

        public override void OnAdd(AddedCommand added)
        {
            onAdd?.Invoke(added);
        }

        public override void OnPatched(ComparisionContext patch)
        {
            onPatched?.Invoke(patch);
        }
    }

    private static PatchResult PatchWithFixups(string first, string second, params PatchFixup[] fixups)
    {
        return ConfigurationSection.Compare(ConfigurationSection.Parse(first), ConfigurationSection.Parse(second)).Patch(new PatchOptions { Fixups = [.. PatchFixups.BuiltIn, .. fixups] });
    }

    [Test(Description = "A command can need a different command to remove it")]
    public void PatchFixupReplace01()
    {
        var fixup = new TestPatchFixup(removed =>
        {
            if (removed.Command.StartsWith("logging console "))
                removed.Replace("logging console debugging");
        });

        var patch = PatchWithFixups("hostname a\nlogging console warnings\n", "hostname a\n", fixup);

        Assert.That(patch.ToString(), Is.EqualTo($"< logging console debugging{Environment.NewLine}"));
        Assert.That(patch.AppliedFixups.Select(item => item.ToString()), Is.EqualTo(new[] { @"Test: \logging console warnings removed with 'logging console debugging'" }));
        Assert.That(patch.AppliedFixups[0].Fixup, Is.SameAs(fixup));
    }

    [Test(Description = "Skipped commands are not in the patch, and the children of a command that is not added are not either")]
    public void PatchFixupSkip01()
    {
        var fixup = new TestPatchFixup(
            removed =>
            {
                if (removed.Command.StartsWith("username "))
                    removed.Skip();
            },
            added =>
            {
                if (added.Command == "interface Gi0/2")
                    added.Skip();
                else if (added.Command.StartsWith("description "))
                    added.Replace(added.Command.ToUpperInvariant());
            });

        var patch = PatchWithFixups("username a\nusername b\ninterface Gi0/1\n shutdown\n", "interface Gi0/1\n description test\ninterface Gi0/2\n description other\n", fixup);

        Assert.That(patch.ToString(), Is.EqualTo("  interface Gi0/1\n<  no shutdown\n  interface Gi0/1\n>  DESCRIPTION TEST\n".Replace("\n", Environment.NewLine)));
        Assert.That(patch.AppliedFixups.Select(item => item.ToString()), Is.EquivalentTo(new[]
        {
            "Test: 2 commands not removed",
            @"Test: \interface Gi0/1\description test added with 'DESCRIPTION TEST'",
            @"Test: \interface Gi0/2 not added",
            @"Test: \interface Gi0/2\description other added with 'DESCRIPTION OTHER'"
        }));
    }

    [Test(Description = "A command that is lost can be anywhere in the configuration, and is added again with its children")]
    public void PatchFixupRestore01()
    {
        var fixup = new TestPatchFixup(removed =>
        {
            foreach (var section in removed.Section.Root.Descendants().Where(section => section.Command is "b" or "c" or "d" or "x"))
                removed.Restore(section);
        });

        var patch = PatchWithFixups("x\na\n b\n  b.1\n  b.2\nd\n", "a\n b\n  b.1\n  b.3\n c\nd\n", fixup);

        // the section that is only in the first configuration is not added
        Assert.That(patch.ToString(), Is.EqualTo("""
              a
               b
            <   no b.2
            < no x
              a
            >  b
            >   b.1
            >   b.3
            >  c
            > d

            """));
        Assert.That(patch.AppliedFixups.Select(item => item.ToString()), Is.EqualTo(new[] { @"Test: \a\b added again because of \x", @"Test: \d added again because of \x" }));
    }

    [TestCase("test 1\n a\n b 10\n", "test 1\n a\n b 20\n", "test 1\n no b 10\nno test 1\ntest 1\n a\n b 20\n", Description = "A section that cannot be changed")]
    [TestCase("policy-map A\n class B\n  police 1\n class C\n  police 1\n class class-default\n  police 1\n", "policy-map A\n class B\n  police 2\n class C\n  police 1\n class class-default\n  police 1\n", "policy-map A\n no class C\n class B\n  no police 1\n no class B\npolicy-map A\n class B\n  police 2\n class C\n  police 1\n", Description = "The sections after it stay after it")]
    public void PatchFixupRecreate01(string first, string second, string expected)
    {
        var fixup = new TestPatchFixup(removed =>
        {
            if (removed.ParentCommand is "test 1" or "class B")
                removed.Recreate(removed.Section.Parent!);
        });

        Assert.That(PatchWithFixups(first, second, fixup).Section.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The whole patch can be changed, and everything in it is marked")]
    public void PatchFixupPatched01()
    {
        // interfaces are enabled after everything else is configured
        var fixup = new TestPatchFixup(onPatched: patch =>
        {
            foreach (var command in patch.Section.Search("^interface ", "^no shutdown$"))
            {
                var section = command.Parent!;
                command.RemoveSelf();
                patch.Section.Add(section.Command).Add("no shutdown");

                if (section.Count == 0)
                    section.RemoveSelf();
            }
        });

        var patch = PatchWithFixups("interface Gi0/1\n shutdown\n", "interface Gi0/1\n ip address 10.0.0.1 255.255.255.0\nrouter ospf 1\n network 10.0.0.0 0.0.0.255 area 0\n", fixup);

        Assert.That(patch.ToString(), Is.EqualTo("""
              interface Gi0/1
            >  ip address 10.0.0.1 255.255.255.0
            > router ospf 1
            >  network 10.0.0.0 0.0.0.255 area 0
            > interface Gi0/1
            >  no shutdown

            """));
        Assert.That(patch.SectionMatch.Keys, Is.EquivalentTo(patch.Section.Descendants()));
        Assert.That(patch.AppliedFixups, Has.Count.EqualTo(1));
    }

    [Test(Description = "The built-in fixups can be left out")]
    public void PatchFixupBuiltIn01()
    {
        var comparison = ConfigurationSection.Compare(ConfigurationSection.Parse("access-list 10 permit 10.0.0.1\naccess-list 10 permit 10.0.0.2\n"), ConfigurationSection.Parse("access-list 10 permit 10.0.0.1\n"));
        var options = new PatchOptions { Fixups = [.. PatchFixups.BuiltIn.Where(fixup => fixup is not NumberedAccessListFixup)] };

        Assert.That(comparison.Patch().Section.ToString(), Is.EqualTo("no access-list 10\naccess-list 10 permit 10.0.0.1\n".Replace("\n", Environment.NewLine)));
        Assert.That(comparison.Patch(options).Section.ToString(), Is.EqualTo($"no access-list 10 permit 10.0.0.2{Environment.NewLine}"));
        Assert.That(comparison.Patch(options).AppliedFixups, Is.Empty);
    }

    [Test(Description = "The changes of a certificate are recorded once, and not for each line")]
    public void PatchFixupCertificate01()
    {
        var patch = PatchWithFixups("crypto pki certificate chain TEST\n certificate 01\n  30820001\n  30820002\n  quit\n", "crypto pki certificate chain TEST\n certificate 01\n  30820003\n  30820004\n  quit\n");

        Assert.That(patch.AppliedFixups.Select(item => item.ToString()), Is.EqualTo(new[]
        {
            @"CertificateFixup: \crypto pki certificate chain TEST\certificate 01 removed and added again because of \crypto pki certificate chain TEST\certificate 01\30820003",
            @"CertificateFixup: \crypto pki certificate chain TEST\certificate 01 3 commands not removed"
        }));
    }

    [Test]
    public void PatchFixupInvalid01()
    {
        var other = ConfigurationSection.Parse("a\n");

        Assert.Throws<ArgumentException>(() => PatchWithFixups("a\n", "", new TestPatchFixup(removed => removed.Restore(other[0]))));
        Assert.Throws<ArgumentException>(() => PatchWithFixups("a\n", "", new TestPatchFixup(removed => removed.Recreate(other[0]))));
        Assert.Throws<ArgumentNullException>(() => ConfigurationSection.Compare(other, other).Patch(null!));
    }

    [Test(Description = "The device removes every command of a neighbor together with its AS number")]
    public void PatchFixupNeighbor01()
    {
        var text = "router bgp 65000\n neighbor 10.0.0.1 remote-as 65001\n neighbor 10.0.0.1 description Core\n neighbor 10.0.0.1 password old\n neighbor 10.0.0.10 remote-as 65010\n neighbor 10.0.0.10 description Other\n address-family ipv4\n  neighbor 10.0.0.1 activate\n  neighbor 10.0.0.10 activate\n exit-address-family\n address-family ipv4 vrf A\n  neighbor 10.0.0.1 remote-as 65100\n  neighbor 10.0.0.1 activate\n exit-address-family\n";
        var patch = PatchWithFixups(text, text.Replace("65001", "65002").Replace(" neighbor 10.0.0.1 password old\n", ""));

        // the other neighbors are not changed, which includes the one in the VRF
        Assert.That(patch.ToString(), Is.EqualTo("""
              router bgp 65000
            <  no neighbor 10.0.0.1 password old
            <  no neighbor 10.0.0.1 remote-as 65001
              router bgp 65000
            >  neighbor 10.0.0.1 remote-as 65002
            >  neighbor 10.0.0.1 description Core
               address-family ipv4
            >   neighbor 10.0.0.1 activate

            """));
        Assert.That(patch.AppliedFixups.Select(item => item.ToString()), Is.EqualTo(new[]
        {
            @"BgpNeighborFixup: \router bgp 65000\neighbor 10.0.0.1 description Core added again because of \router bgp 65000\neighbor 10.0.0.1 remote-as 65001",
            @"BgpNeighborFixup: \router bgp 65000\address-family ipv4\neighbor 10.0.0.1 activate added again because of \router bgp 65000\neighbor 10.0.0.1 remote-as 65001"
        }));
    }

    [TestCase(" neighbor 10.0.0.1 remote-as 65001\n neighbor 10.0.0.1 description Core\n", "", " no neighbor 10.0.0.1 description Core\n no neighbor 10.0.0.1 remote-as 65001\n", Description = "Nothing is added again when the neighbor is removed")]
    [TestCase(" neighbor 10.0.0.1 remote-as 65001\n neighbor 10.0.0.1 description Core\n", " neighbor 10.0.0.1 remote-as 65001\n neighbor 10.0.0.1 description Edge\n", " no neighbor 10.0.0.1 description Core\nrouter bgp 65000\n neighbor 10.0.0.1 description Edge\n", Description = "The neighbor is not removed")]
    [TestCase(" neighbor A peer-group\n neighbor 10.0.0.1 remote-as 65001\n neighbor 10.0.0.1 description Core\n", " neighbor A peer-group\n neighbor 10.0.0.1 peer-group A\n neighbor 10.0.0.1 description Core\n", " no neighbor 10.0.0.1 remote-as 65001\nrouter bgp 65000\n neighbor 10.0.0.1 peer-group A\n neighbor 10.0.0.1 description Core\n")]
    public void PatchFixupNeighbor02(string first, string second, string expected)
    {
        var patch = PatchWithFixups($"router bgp 65000\n bgp log-neighbor-changes\n{first}", $"router bgp 65000\n bgp log-neighbor-changes\n{second}");

        Assert.That(patch.Section.ToString(), Is.EqualTo($"router bgp 65000\n{expected}".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The dependent commands of a command that is added are only restored when the fixup asks for it")]
    public void PatchFixupDependentLines01()
    {
        const string first = "a\n name (1)\n x (1) z\n x 1 z\n b\n  x (1) y\n   y.1\nx (1) z\n";
        const string second = "a\n set (1)\n x (1) z\n x 1 z\n b\n  x (1) y\n   y.1\nx (1) z\n";

        Assert.That(PatchWithFixups(first, second, new DependentLinesFixup(@"^set (?<value>\S+)$", "^x {value} [yz]{1}$")).Section.ToString(), Is.EqualTo("a\n no name (1)\na\n set (1)\n".Replace("\n", Environment.NewLine)));
        Assert.That(PatchWithFixups(first, second, new DependentLinesFixup(@"^set (?<value>\S+)$", "^x {value} [yz]{1}$") { IncludeAdded = true }).Section.ToString(), Is.EqualTo("a\n no name (1)\na\n set (1)\n x (1) z\n b\n  x (1) y\n   y.1\n".Replace("\n", Environment.NewLine)));
        Assert.That(PatchWithFixups(first, second, new DependentLinesFixup("^name ", "^b$")).Section.ToString(), Is.EqualTo("a\n no name (1)\na\n set (1)\n b\n  x (1) y\n   y.1\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("^a (?<name>.*)$", "^b {other}$")]
    [TestCase("^a (", "^b$")]
    [TestCase("^a$", "^b (")]
    public void PatchFixupDependentLines02(string commandPattern, string dependentPattern)
    {
        Assert.That(() => new DependentLinesFixup(commandPattern, dependentPattern), Throws.InstanceOf<ArgumentException>());
        Assert.DoesNotThrow(() => new DependentLinesFixup("^a$", @"^\p{Lu}{2}$"));
    }

    [TestCase(" vrf forwarding A\n", " vrf forwarding B\n", " no vrf forwarding A\ninterface Gi0/1\n vrf forwarding B\n", Description = "The interface is moved to another VRF")]
    [TestCase("", " vrf forwarding A\n", " vrf forwarding A\n", Description = "The interface is added to a VRF")]
    [TestCase(" ip vrf forwarding A\n", "", " no ip vrf forwarding A\ninterface Gi0/1\n", Description = "The interface is removed from a VRF")]
    public void PatchFixupVrf01(string first, string second, string expected)
    {
        const string addresses = " ip address 10.0.0.1 255.255.255.0\n ip address 10.0.1.1 255.255.255.0 secondary\n ipv6 address 2001:DB8::1/64\n";

        var patch = PatchWithFixups($"interface Gi0/1\n{first}{addresses} negotiation auto\n", $"interface Gi0/1\n{second}{addresses} negotiation auto\n");

        Assert.That(patch.Section.ToString(), Is.EqualTo($"interface Gi0/1\n{expected}{addresses}".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "Only the VRF of an interface removes other commands")]
    public void PatchFixupVrf02()
    {
        var patch = PatchWithFixups("aaa group server radius A\n ip vrf forwarding A\n ip radius source-interface Loopback0\n", "aaa group server radius A\n ip vrf forwarding B\n ip radius source-interface Loopback0\n");

        Assert.That(patch.Section.ToString(), Is.EqualTo("aaa group server radius A\n no ip vrf forwarding A\naaa group server radius A\n ip vrf forwarding B\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The commands of the router are not entered in the address family before them")]
    public void PatchFixupAddressFamily01()
    {
        var first = "router bgp 65000\n bgp log-neighbor-changes\n neighbor 10.0.0.1 remote-as 65001\n address-family ipv4\n  neighbor 10.0.0.1 activate\n  neighbor 10.0.0.1 send-community\n exit-address-family\n address-family vpnv4\n  neighbor 10.0.0.1 activate\n exit-address-family\n";
        var second = "router bgp 65000\n bgp log-neighbor-changes\n address-family ipv4\n exit-address-family\n address-family vpnv4\n exit-address-family\n";

        var patch = PatchWithFixups(first, second);

        Assert.That(patch.ToString(), Is.EqualTo("""
              router bgp 65000
               address-family vpnv4
            <   no neighbor 10.0.0.1 activate
               address-family ipv4
            <   no neighbor 10.0.0.1 send-community
            <   no neighbor 10.0.0.1 activate
                exit
            <  no neighbor 10.0.0.1 remote-as 65001

            """));
        Assert.That(patch.AppliedFixups.Last().ToString(), Is.EqualTo(@"AddressFamilyExitFixup: added \router bgp 65000\address-family ipv4\exit"));

        // a new address family already has a command that leaves it
        Assert.That(PatchWithFixups("", first).Section.ToString(), Is.EqualTo(first.Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The patch does not leave an address family that it did not enter")]
    public void PatchFixupAddressFamily02()
    {
        var first = "router bgp 65000\n address-family ipv6\n exit-address-family\n";
        var second = "router bgp 65000\n address-family ipv4\n  network 10.0.0.0\n exit-address-family\n address-family vpnv4\n exit-address-family\n address-family ipv6\n exit-address-family\n address-family ipv4 vrf A\n exit-address-family\n";

        Assert.That(PatchWithFixups(first, second).Section.ToString(), Is.EqualTo("""
            router bgp 65000
             address-family ipv4
              network 10.0.0.0
             address-family vpnv4
             exit-address-family
             address-family ipv4 vrf A
             exit-address-family

            """));
    }

    [Test(Description = "Nothing is lost when a configuration is not indented correctly")]
    public void PatchFixupAddressFamily03()
    {
        Assert.That(PatchWithFixups("", "a\nexit-address-family\n b\n").Section.ToString(), Is.EqualTo("a\nexit-address-family\n b\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase(" vrf forwarding A\n", " vrf forwarding B\n", " no ip address 10.0.0.1 255.255.255.0\n no vrf forwarding A\ninterface Gi0/1\n vrf forwarding B\n", Description = "The interface is moved to another VRF")]
    [TestCase("", " vrf forwarding A\n", " no ip address 10.0.0.1 255.255.255.0\ninterface Gi0/1\n vrf forwarding A\n", Description = "The interface is added to a VRF")]
    [TestCase(" vrf forwarding A\n", "", " no ip address 10.0.0.1 255.255.255.0\n no vrf forwarding A\ninterface Gi0/1\n", Description = "The interface is removed from a VRF")]
    public void PatchFixupVrf03(string first, string second, string expected)
    {
        const string secondary = " ip address 10.0.9.1 255.255.255.0 secondary\n";

        // the address is changed together with the VRF, so the old address is not added again
        var patch = PatchWithFixups($"interface Gi0/1\n{first} ip address 10.0.0.1 255.255.255.0\n", $"interface Gi0/1\n{second} ip address 10.0.0.2 255.255.255.0\n");

        Assert.That(patch.Section.ToString(), Is.EqualTo($"interface Gi0/1\n{expected} ip address 10.0.0.2 255.255.255.0\n".Replace("\n", Environment.NewLine)));
        Assert.That(patch.AppliedFixups, Is.Empty);

        // the secondary address did not change, but the device removes it, and it has to be after the new address
        // the device does not accept the removal of the primary address while there is a secondary address
        patch = PatchWithFixups($"interface Gi0/1\n{first} ip address 10.0.0.1 255.255.255.0\n{secondary}", $"interface Gi0/1\n{second} ip address 10.0.0.2 255.255.255.0\n{secondary}");

        Assert.That(patch.Section.ToString(), Is.EqualTo($"interface Gi0/1\n{expected} ip address 10.0.0.2 255.255.255.0\n{secondary}".Replace(" no ip address 10.0.0.1 255.255.255.0\n", "").Replace("interface Gi0/1\ninterface Gi0/1\n", "interface Gi0/1\n").Replace("\n", Environment.NewLine)));
    }

    [TestCase("allowed vlan 10,20\n add 30\n add 40\n", "allowed vlan 10,20\n add 30\n add 41\n", " allowed vlan 10,20\n add 30\n add 41\n", Description = "The last part is changed")]
    [TestCase("allowed vlan 10,20\n add 30\n", "allowed vlan 10,20\n", " allowed vlan 10,20\n", Description = "The last part is removed")]
    [TestCase("allowed vlan 10,20\n add 30\n", "allowed vlan 10\n add 30\n", " allowed vlan 10\n add 30\n", Description = "The first part is changed")]
    [TestCase("allowed vlan 10,20\n", "allowed vlan 10,20\n add 30\n", " add 30\n", Description = "Nothing is removed")]
    [TestCase("allowed vlan 10,20\n add 30\n", "", " no allowed vlan\n", Description = "The whole list is removed")]
    public void PatchFixupAllowedVlan01(string first, string second, string expected)
    {
        var patch = PatchWithFixups(GetConfiguration(first), GetConfiguration(second));

        Assert.That(patch.Section.ToString(), Is.EqualTo($"interface Gi0/1\n{GetCommands(expected)}".Replace("\n", Environment.NewLine)));

        static string GetConfiguration(string list) => $"interface Gi0/1\n switchport mode trunk\n{GetCommands(list.Length == 0 ? "" : $" {list}")}";

        static string GetCommands(string list) => list.Replace(" add ", " allowed vlan add ").Replace("allowed vlan", "switchport trunk allowed vlan");
    }

    [TestCase(" ip address 10.0.9.1 255.255.255.0 secondary\n ip address 10.0.0.1 255.255.255.0\n", "", " no ip address 10.0.9.1 255.255.255.0 secondary\n no ip address 10.0.0.1 255.255.255.0\n", Description = "The order of IOS 15.2")]
    [TestCase(" ip address 10.0.0.1 255.255.255.0\n ip address 10.0.9.1 255.255.255.0 secondary\n", "", " no ip address 10.0.9.1 255.255.255.0 secondary\n no ip address 10.0.0.1 255.255.255.0\n")]
    [TestCase(" ip address 10.0.9.1 255.255.255.0 secondary\n ip address 10.0.0.1 255.255.255.0\n", " ip address 10.0.9.1 255.255.255.0 secondary\n ip address 10.0.0.2 255.255.255.0\n", " ip address 10.0.0.2 255.255.255.0\n", Description = "The secondary address stays")]
    [TestCase(" ip address 10.0.9.1 255.255.255.0 secondary\n ip address 10.0.0.1 255.255.255.0\n", " ip address 10.0.0.1 255.255.255.0 secondary\n ip address 10.0.9.1 255.255.255.0\n", " no ip address 10.0.9.1 255.255.255.0 secondary\n no ip address 10.0.0.1 255.255.255.0\ninterface Gi0/1\n ip address 10.0.0.1 255.255.255.0 secondary\n ip address 10.0.9.1 255.255.255.0\n", Description = "The addresses are swapped")]
    public void PatchFixupIpAddress01(string first, string second, string expected)
    {
        var patch = PatchWithFixups($"interface Gi0/1\n{first} negotiation auto\n", $"interface Gi0/1\n{second} negotiation auto\n");

        Assert.That(patch.Section.ToString(), Is.EqualTo($"interface Gi0/1\n{expected}".Replace("\n", Environment.NewLine)));
        Assert.That(patch.SectionMatch.Keys, Is.EquivalentTo(patch.Section.Descendants()));
    }

    [TestCase(" vrf forwarding A\n", " vrf forwarding B\n", " no ip helper-address 10.0.0.9\n no vrf forwarding A\ninterface Gi0/1\n vrf forwarding B\n")]
    [TestCase("", " vrf forwarding A\n", " no ip helper-address 10.0.0.9\ninterface Gi0/1\n vrf forwarding A\n")]
    [TestCase(" vrf forwarding A\n", "", " no ip helper-address 10.0.0.9\n no vrf forwarding A\ninterface Gi0/1\n")]
    public void PatchFixupVrf04(string first, string second, string expected)
    {
        // the device adds the name of the old VRF to the helper addresses that do not have one
        const string helperAddresses = " ip helper-address 10.0.0.9\n ip helper-address vrf C 10.0.0.8\n";

        var patch = PatchWithFixups($"interface Gi0/1\n{first}{helperAddresses}", $"interface Gi0/1\n{second}{helperAddresses}");

        Assert.That(patch.Section.ToString(), Is.EqualTo($"interface Gi0/1\n{expected}{helperAddresses}".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The device also removes the members of a peer group")]
    public void PatchFixupNeighbor03()
    {
        var text = "router bgp 65000\n bgp log-neighbor-changes\n neighbor PG peer-group\n neighbor PG remote-as 65100\n neighbor PG description Group\n neighbor 10.0.0.1 peer-group PG\n neighbor 10.0.0.1 description Member\n neighbor 10.0.0.2 remote-as 65002\n neighbor 10.0.0.2 description Other\n neighbor 10.0.0.3 peer-group PG2\n address-family vpnv4\n  neighbor PG send-community extended\n  neighbor 10.0.0.1 activate\n  neighbor 10.0.0.2 activate\n exit-address-family\n";

        Assert.That(PatchWithFixups(text, text.Replace("65100", "65101")).Section.ToString(), Is.EqualTo("""
            router bgp 65000
             no neighbor PG remote-as 65100
            router bgp 65000
             neighbor PG peer-group
             neighbor PG remote-as 65101
             neighbor PG description Group
             neighbor 10.0.0.1 peer-group PG
             neighbor 10.0.0.1 description Member
             address-family vpnv4
              neighbor PG send-community extended
              neighbor 10.0.0.1 activate

            """));
    }

    [Test(Description = "The sequence number of an entry does not matter when it is removed from a numbered access list")]
    public void PatchFixupNumberedAccessList01()
    {
        var patch = PatchWithFixups("access-list 10 10 permit 10.0.0.1\naccess-list 10 20 permit 10.0.0.2\naccess-list 100 permit ip any any\n", "access-list 10 10 permit 10.0.0.1\naccess-list 100 permit ip any any\n");

        Assert.That(patch.Section.ToString(), Is.EqualTo("no access-list 10\naccess-list 10 10 permit 10.0.0.1\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("crypto key pubkey-chain rsa\n named-key A\n  key-string\n   3082 0001\n  quit\n", "crypto key pubkey-chain rsa\n named-key A\n", "crypto key pubkey-chain rsa\n no named-key A\ncrypto key pubkey-chain rsa\n named-key A\n")]
    [TestCase("crypto key pubkey-chain rsa\n named-key A\n  key-string\n   3082 0001\n  quit\n", "crypto key pubkey-chain rsa\n", "crypto key pubkey-chain rsa\n no named-key A\n")]
    [TestCase("ip sla 1\n http raw http://192.0.2.1\n http-raw-request\n  GET /a\n  exit\n", "ip sla 1\n http raw http://192.0.2.1\n http-raw-request\n  GET /b\n  exit\n", "no ip sla 1\nip sla 1\n http raw http://192.0.2.1\n http-raw-request\n  GET /b\n  exit\n")]
    public void PatchFixupTextEntry01(string first, string second, string expected)
    {
        // the device reads everything after 'no key-string' and 'no http-raw-request' as text
        Assert.That(PatchWithFixups(first, second).Section.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "A scheduled operation cannot be changed, and its schedule is removed together with it")]
    public void PatchFixupIpSla01()
    {
        const string other = "ip sla 10\n icmp-echo 10.0.0.2\nip sla schedule 10 life forever start-time now\n";
        const string first = $"ip sla 1\n icmp-echo 10.0.0.1\n  frequency 10\nip sla schedule 1 life forever start-time now\n{other}ip sla reaction-configuration 1 react timeout threshold-type immediate\n";

        Assert.That(PatchWithFixups(first, first.Replace("frequency 10", "frequency 20")).Section.ToString(), Is.EqualTo("""
            no ip sla 1
            ip sla 1
             icmp-echo 10.0.0.1
              frequency 20
            ip sla schedule 1 life forever start-time now
            ip sla reaction-configuration 1 react timeout threshold-type immediate

            """));

        // the schedule can be changed on its own, and nothing is added again when the operation is removed
        Assert.That(PatchWithFixups(first, first.Replace("schedule 1 life forever", "schedule 1 life 60")).Section.ToString(), Is.EqualTo("no ip sla schedule 1 life forever start-time now\nip sla schedule 1 life 60 start-time now\n".Replace("\n", Environment.NewLine)));
        Assert.That(PatchWithFixups(first, other).Section.ToString(), Is.EqualTo("no ip sla reaction-configuration 1 react timeout threshold-type immediate\nno ip sla schedule 1 life forever start-time now\nno ip sla 1\n".Replace("\n", Environment.NewLine)));
    }

    [Test(Description = "The device ignores the command when it does not have a text")]
    public void PatchFixupBanner01()
    {
        var patch = PatchWithFixups("ip admission auth-proxy-banner http ^C\nline one\nline two\n^C\naaa authentication banner ^Ctext^C\n", "");

        Assert.That(patch.Section.ToString(), Is.EqualTo("no aaa authentication banner\nno ip admission auth-proxy-banner http ^x^\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("interface Vlan10\n shutdown\n ip address 10.0.0.1 255.255.255.0\n", "", "interface Vlan10\n no ip address 10.0.0.1 255.255.255.0\nno interface Vlan10\n")]
    [TestCase("interface Vlan10\n shutdown\n", "", "no interface Vlan10\n", Description = "The interface does not have other commands")]
    [TestCase("interface Vlan10\n shutdown\n", "interface Vlan10\n", "interface Vlan10\n no shutdown\n", Description = "The interface stays")]
    [TestCase("interface Vlan10\n shutdown\ninterface Vlan100\n shutdown\n", "interface Vlan100\n", "interface Vlan100\n no shutdown\nno interface Vlan10\n", Description = "Another interface is removed")]
    [TestCase("interface Vlan10\n no shutdown\n", "", "interface Vlan10\n shutdown\nno interface Vlan10\n", Description = "The interface is shut down before it is removed")]
    [TestCase("router bgp 1\n neighbor A peer-group\n neighbor A shutdown\n neighbor 10.0.0.1 remote-as 2\n neighbor 10.0.0.1 shutdown\n neighbor 10.0.0.10 remote-as 2\n neighbor 10.0.0.10 shutdown\n", "router bgp 1\n neighbor 10.0.0.10 remote-as 2\n", "router bgp 1\n no neighbor 10.0.0.10 shutdown\n no neighbor 10.0.0.1 remote-as 2\n no neighbor A peer-group\n")]
    public void PatchFixupShutdown01(string first, string second, string expected)
    {
        var patch = PatchWithFixups(first, second);

        Assert.That(patch.Section.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
        Assert.That(patch.SectionMatch.Keys, Is.EquivalentTo(patch.Section.Descendants()));
    }

    [TestCase("username a privilege 15 password 7 01\n", "username a privilege 15 password 7 02\n", "username a privilege 15 password 7 02\n", Description = "The password is changed")]
    [TestCase("username a privilege 15 secret 5 x\n", "username a privilege 5 secret 9 y\n", "username a privilege 5 secret 9 y\n", Description = "The type of the secret and the privilege are changed")]
    [TestCase("username a nopassword\n", "username a secret 9 y\n", "username a secret 9 y\n")]
    [TestCase("username a secret 5 x\n", "username a privilege 15 secret 5 x\n", "username a privilege 15 secret 5 x\n", Description = "An option is added")]
    [TestCase("username a password 5 x  role network-admin\n", "username a password 5 y  role network-admin\n", "username a password 5 y  role network-admin\n", Description = "NX-OS")]
    [TestCase("username a password 7 01\n", "username a secret 9 y\n", "no username a\nusername a secret 9 y\n", Description = "A secret cannot replace a password")]
    [TestCase("username a privilege 15 secret 5 x\n", "username a secret 5 x\n", "no username a\nusername a secret 5 x\n", Description = "The privilege stays when it is left out")]
    [TestCase("username a access-class 23 secret 5 x\n", "username a access-class 24 secret 5 x\n", "no username a\nusername a access-class 24 secret 5 x\n")]
    [TestCase("username a secret 5 x\nusername a autocommand show clock\n", "username a secret 5 x\n", "no username a\nusername a secret 5 x\n", Description = "The device removes the whole user")]
    [TestCase("username a secret 5 x\nusername a autocommand show clock\n", "username a secret 5 y\nusername a autocommand show clock\n", "username a secret 5 y\n")]
    [TestCase("username a secret 5 x\nusername a autocommand show clock\nusername ab secret 5 x\n", "username ab secret 5 x\n", "no username a\n", Description = "Another user has a longer name")]
    public void PatchFixupUsername01(string first, string second, string expected)
    {
        var patch = PatchWithFixups(first, second);

        Assert.That(patch.Section.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
        Assert.That(patch.SectionMatch.Keys, Is.EquivalentTo(patch.Section.Descendants()));
    }

    [Test(Description = "The user is removed right before the new command, and not together with everything else that is removed")]
    public void PatchFixupUsername02()
    {
        var patch = PatchWithFixups("hostname a\nusername a password 7 01\nvlan 10\n", "hostname b\nvlan 20\nusername a secret 9 y\n");

        Assert.That(patch.ToString(), Is.EqualTo("< no vlan 10\n< no hostname a\n> hostname b\n> vlan 20\n< no username a\n> username a secret 9 y\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("enable secret 5 x", "enable secret 9 y")]
    [TestCase("enable password 7 01", "enable password 7 02")]
    [TestCase("tacacs-server key 7 01", "tacacs-server key 7 02")]
    [TestCase("radius-server host 10.0.0.1 auth-port 1812 acct-port 1813 key 7 01", "radius-server host 10.0.0.1 auth-port 1812 acct-port 1813 key 7 02")]
    [TestCase("tacacs server A\n key 7 01", "tacacs server A\n key 7 02")]
    [TestCase("radius server A\n key 7 01", "radius server A\n key 7 02")]
    [TestCase("line vty 0 4\n password 7 01", "line vty 0 4\n password 7 02")]
    [TestCase("router bgp 1\n neighbor 10.0.0.1 password 7 01", "router bgp 1\n neighbor 10.0.0.1 password 7 02")]
    [TestCase("key chain A\n key 1\n  key-string 7 01", "key chain A\n key 1\n  key-string 7 02")]
    [TestCase("interface Gi0/1\n ip ospf authentication-key 7 01", "interface Gi0/1\n ip ospf authentication-key 7 02")]
    [TestCase("interface Gi0/1\n standby 1 authentication md5 key-string 7 01", "interface Gi0/1\n standby 1 authentication md5 key-string 7 02")]
    public void PatchFixupPassword01(string first, string second)
    {
        // the new password replaces the old one
        Assert.That(PatchWithFixups($"{first}\n", $"{second}\n").Section.ToString(), Is.EqualTo($"{second}\n".Replace("\n", Environment.NewLine)));
    }

    [TestCase("enable secret 5 x\n", "enable password 7 01\n", "no enable secret 5 x\nenable password 7 01\n", Description = "These are different passwords")]
    [TestCase("enable secret level 5 5 x\n", "enable secret 5 y\n", "no enable secret level 5 5 x\nenable secret 5 y\n")]
    [TestCase("tacacs server A\n key 7 01\n", "tacacs server A\n", "tacacs server A\n no key 7 01\n")]
    [TestCase("router bgp 1\n neighbor 10.0.0.1 password 7 01\n", "router bgp 1\n neighbor 10.0.0.2 password 7 01\n", "router bgp 1\n no neighbor 10.0.0.1 password 7 01\nrouter bgp 1\n neighbor 10.0.0.2 password 7 01\n")]
    [TestCase("interface Gi0/1\n ip ospf message-digest-key 1 md5 7 01\n", "interface Gi0/1\n ip ospf message-digest-key 1 md5 7 02\n", "interface Gi0/1\n no ip ospf message-digest-key 1 md5 7 01\ninterface Gi0/1\n ip ospf message-digest-key 1 md5 7 02\n", Description = "The device refuses a key that already exists")]
    public void PatchFixupPassword02(string first, string second, string expected)
    {
        Assert.That(PatchWithFixups(first, second).Section.ToString(), Is.EqualTo(expected.Replace("\n", Environment.NewLine)));
    }
}
