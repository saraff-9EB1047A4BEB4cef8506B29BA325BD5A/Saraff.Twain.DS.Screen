If Session.Property("RS")<>"1" Then
 If Session.Property("N8")="1" Then Session.Property("RUNTIME")="net8"
 If Session.Property("N48")="1" Then Session.Property("RUNTIME")="net48"
End If
