# JEO3

**A database exploration and development platform built with C#, .NET, and Blazor.**

Live Demo: [JEO3.com](https://jeo3.com/)

## Overview

JEO3 is a database exploration and development platform built around a central idea: represent an entire database as an interconnected object model that can be generated, compiled, inspected, and traversed as C#.

Rather than relying on an ORM or a database-specific management framework, JEO3 retrieves live database metadata through its provider architecture and builds its own representation of the database. That model becomes the foundation for schema exploration, relationship analysis, C# generation, SQL generation, and database scripting.

The application is built with ASP.NET Core, Blazor, and .NET 11.

## Core Architecture

### Database Object Model (DBOM)

The DBOM is the foundation of JEO3.

Database metadata is retrieved and assembled into a cross-referenced object model representing the database's structures and relationships. JEO3 generates C# from that model, compiles it into an assembly, and loads it for runtime inspection through reflection.

This makes the database itself the object model—not simply a collection of generated table classes.

The resulting model provides a common foundation for:

- Navigating databases, schemas, tables, columns, indexes, and relationships.
- Exploring foreign keys and related database objects.
- Analyzing relational paths and database-wide structure.
- Generating C# models and supporting code.
- Generating SQL and database scripts.

### Provider Architecture

JEO3 uses a provider-based architecture built on ADO.NET, without an ORM.

Database connectivity, metadata retrieval, and execution are separated from the application’s schema model and higher-level functionality. Providers supply the metadata needed to construct the same underlying object model across different database systems.

The architecture is designed to be provider-agnostic, with SQL Server, Oracle, and PostgreSQL providers.

### Linear-Unique Relationship Traversal

A separate foundational component of JEO3 is its linear-unique relationship traversal system.

Starting from a root table, it explores relational paths while prioritizing unique linear traversal before revisiting cycles. This produces usable relationship paths and joins without immediately expanding into redundant paths or circular relationships.

The traversal provides a reusable foundation for:

- Generating multi-table SQL joins.
- Analyzing relationships from a selected root.
- Identifying unique paths through complex schemas.
- Supporting database diagrams and relationship visualizations.

## Code and SQL Generation

JEO3 uses the DBOM as the basis for two distinct generation capabilities.

**C# Generation**

Generates C# representations and supporting code from live database metadata. Generated code can be compiled into assemblies and loaded at runtime, allowing the application to work directly with the generated database model.

**SQL Generation and Scripting**

Generates SQL from database metadata for operations at the database, schema, and table levels. Capabilities include database reconstruction scripts, object definitions, table CRUD procedures, and scripts for inspecting individual database objects.

## SQL Server Monitoring

JEO3 also includes SQL Server monitoring capabilities built around SQL Server DMVs, WMI, and Extended Events.

The monitoring components explore server activity and expose information such as wait statistics, expensive queries, blocking activity, and deadlocks.

## Technology

- C# / .NET 11
- ASP.NET Core / Blazor
- ADO.NET
- SQL Server, Oracle, and PostgreSQL
- Roslyn compilation and runtime reflection
- SQL Server DMVs, WMI, and Extended Events
