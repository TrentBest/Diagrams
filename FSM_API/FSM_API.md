```mermaid
classDiagram
  direction BT
  class FSM_API {
    + string name
    + Create Create
    + Interaction Interaction
    + Internal Internal
    + Error Error
  }

  class Create {
    + void CreateProcessGroup()
    + void CreateFiniteStateMachine()
    + void CreateInstance()
  }

  class Interaction {
    
    + void Execute()
  }

  class Internal {
    + string name
  }

  class Error {
    + object data
  }

```